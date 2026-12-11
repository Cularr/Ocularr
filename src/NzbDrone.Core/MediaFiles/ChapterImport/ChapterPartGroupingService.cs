using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport
{
    public interface IChapterPartGroupingService
    {
        List<ChapterPartGroup> GroupChapterParts(List<LocalWork> localWorks);
        bool ValidateChapterPartGroup(ChapterPartGroup group, IReadOnlyCollection<int> existingParts = null);
        List<ImportDecision> AllowCompleteSets(List<ImportDecision> decisions);
    }

    public class ChapterPartGroup
    {
        public decimal ChapterNumber { get; set; }
        public int? VolumeNumber { get; set; }
        public string ReleaseGroup { get; set; }
        public string NamingPattern { get; set; }
        public int? ExpectedTotal { get; set; }
        public List<LocalWork> Parts { get; } = [];

        public bool IsComplete => Parts.Select(p => ChapterPartGroupingService.GetChapterInfo(p)?.ChapterPart).Where(p => p.HasValue).Distinct().Count() == Parts.Count &&
                                  ChapterPartValidator.IsCompleteChapterPartSet(Parts.Select(p => ChapterPartGroupingService.GetChapterInfo(p)?.ChapterPart),
                                                                        Parts.Select(p => ChapterPartGroupingService.GetChapterInfo(p)?.ChapterPartTotal).Append(ExpectedTotal));

        public bool HasConflictingTotals => Parts.Select(p => ChapterPartGroupingService.GetChapterInfo(p)?.ChapterPartTotal).Where(t => t.HasValue).Distinct().Count() > 1;

        public bool HasAllPartsFromSameSource => ChapterPartValidator.AreFromSameSource(Parts.Select(p => p.ReleaseGroup));

        public List<int> GetMissingParts(IReadOnlyCollection<int> existingParts = null)
        {
            if (!ExpectedTotal.HasValue)
            {
                return [];
            }

            var presentParts = new HashSet<int>(existingParts ?? []);

            foreach (var part in Parts)
            {
                if (ChapterPartGroupingService.GetChapterInfo(part)?.ChapterPart is { } chapterPart)
                {
                    presentParts.Add(chapterPart);
                }
            }

            var missing = new List<int>();

            for (var i = 1; i <= ExpectedTotal.Value; i++)
            {
                if (!presentParts.Contains(i))
                {
                    missing.Add(i);
                }
            }

            return missing;
        }
    }

    public class ChapterPartGroupingService : IChapterPartGroupingService
    {
        private readonly Logger _logger;

        public ChapterPartGroupingService(Logger logger)
        {
            _logger = logger;
        }

        public List<ChapterPartGroup> GroupChapterParts(List<LocalWork> localWorks)
        {
            var groups = new Dictionary<string, ChapterPartGroup>();

            foreach (var localWork in localWorks)
            {
                var chapterInfo = GetChapterInfo(localWork);

                if (chapterInfo is not { IsChapterPart: true, ChapterPart: not null } ||
                    !ChapterPartValidator.IsSupportedChapterPart(chapterInfo.ChapterPart, chapterInfo.ChapterPartTotal))
                {
                    continue;
                }

                var groupKey = GetGroupKey(localWork, chapterInfo);

                if (!groups.TryGetValue(groupKey, out var group))
                {
                    group = new ChapterPartGroup
                    {
                        ChapterNumber = GetChapterNumber(chapterInfo),
                        VolumeNumber = chapterInfo.VolumeNumbers.Any() ? chapterInfo.VolumeNumbers.First() : null,
                        ReleaseGroup = localWork.ReleaseGroup ?? chapterInfo.ReleaseGroup,
                        NamingPattern = ExtractNamingPattern(chapterInfo),
                        ExpectedTotal = chapterInfo.ChapterPartTotal
                    };
                    groups[groupKey] = group;
                }

                // Update expected total if we find it in a later part
                group.ExpectedTotal ??= chapterInfo.ChapterPartTotal;
                group.Parts.Add(localWork);
            }

            foreach (var group in groups.Values)
            {
                group.Parts.Sort((a, b) =>
                    (GetChapterInfo(a)?.ChapterPart ?? 0).CompareTo(GetChapterInfo(b)?.ChapterPart ?? 0));
            }

            return [.. groups.Values];
        }

        public List<ImportDecision> AllowCompleteSets(List<ImportDecision> decisions)
        {
            var completeParts = GroupChapterParts(decisions.Where(d => d.LocalWork != null).Select(d => d.LocalWork).ToList())
                                .Where(g => g.IsComplete)
                                .SelectMany(g => g.Parts)
                                .Select(p => p.Path)
                                .ToHashSet();

            return decisions.Select(d => d.LocalWork != null && completeParts.Contains(d.LocalWork.Path)
                    ? new ImportDecision(d.LocalWork, d.Rejections.Where(r => r.Reason is not (ImportRejectionReason.ChapterPartDuplicate or ImportRejectionReason.ChapterPartReleaseGroupMismatch or ImportRejectionReason.ChapterPartIncompatible)).ToArray())
                    : d)
                .ToList();
        }

        public bool ValidateChapterPartGroup(ChapterPartGroup group, IReadOnlyCollection<int> existingParts = null)
        {
            if (group.Parts.Count == 0)
            {
                _logger.Debug("Chapter part group has no parts");
                return false;
            }

            string firstReleaseGroup = null;
            var foundFirst = false;

            foreach (var part in group.Parts)
            {
                var releaseGroup = part.ReleaseGroup ?? GetChapterInfo(part)?.ReleaseGroup;

                if (releaseGroup.IsNullOrWhiteSpace())
                {
                    continue;
                }

                if (!foundFirst)
                {
                    firstReleaseGroup = releaseGroup;
                    foundFirst = true;
                }
                else if (!string.Equals(releaseGroup, firstReleaseGroup, System.StringComparison.OrdinalIgnoreCase))
                {
                    _logger.Warn("Chapter part group has parts from different release groups: {0}, {1}", firstReleaseGroup, releaseGroup);
                    return false;
                }
            }

            var seenParts = new HashSet<int>();

            foreach (var part in group.Parts)
            {
                if (GetChapterInfo(part)?.ChapterPart is { } chapterPart && !seenParts.Add(chapterPart))
                {
                    _logger.Warn("Chapter part group has duplicate part number: {0}", chapterPart);
                    return false;
                }
            }

            if (group.HasConflictingTotals)
            {
                _logger.Warn("Chapter part group has parts with different totals");
                return false;
            }

            if (group.ExpectedTotal > ChapterPartValidator.MaxChapterParts)
            {
                _logger.Warn("Chapter part group has {0} parts, at most {1} are supported", group.ExpectedTotal.Value, ChapterPartValidator.MaxChapterParts);
                return false;
            }

            if (group.ExpectedTotal.HasValue && group.Parts.Any(p => GetChapterInfo(p)?.ChapterPart > group.ExpectedTotal))
            {
                _logger.Warn("Chapter part group has parts beyond its total of {0}", group.ExpectedTotal.Value);
                return false;
            }

            if (!group.ExpectedTotal.HasValue &&
                group.Parts.Select(p => GetChapterInfo(p)?.ChapterPart).Where(p => p.HasValue).Select(p => p.Value).Concat(existingParts ?? []).Distinct().Count() < 2)
            {
                _logger.Debug("Chapter part without a total needs another part to be trusted");
                return false;
            }

            return true;
        }

        public static ParsedWorkInfo GetChapterInfo(LocalWork localWork)
        {
            return localWork.ChapterPartInfo;
        }

        private static string GetGroupKey(LocalWork localWork, ParsedWorkInfo chapterInfo)
        {
            var chapterNum = GetChapterNumber(chapterInfo).ToString("0.####", CultureInfo.InvariantCulture);
            var volumeNum = chapterInfo.VolumeNumbers.Any() ? chapterInfo.VolumeNumbers.First() : (int?)null;
            var releaseGroup = localWork.ReleaseGroup ?? chapterInfo.ReleaseGroup ?? "unknown";
            var seriesId = localWork.Series?.Id ?? 0;

            return $"{seriesId}_{volumeNum}_{chapterNum}_{releaseGroup}";
        }

        private static decimal GetChapterNumber(ParsedWorkInfo chapterInfo)
        {
            if (chapterInfo.ChapterNumbers is { Length: > 0 })
            {
                return chapterInfo.ChapterNumbers[0];
            }

            if (chapterInfo.AbsoluteChapterNumbers is { Length: > 0 })
            {
                return chapterInfo.AbsoluteChapterNumbers[0];
            }

            return 0;
        }

        private static string ExtractNamingPattern(ParsedWorkInfo chapterInfo)
        {
            var title = chapterInfo.ReleaseTitle ?? string.Empty;
            return title
                .Replace($"Part {chapterInfo.ChapterPart}", "Part X")
                .Replace($"{chapterInfo.ChapterPart}/{chapterInfo.ChapterPartTotal}", "X/Y")
                .Replace($".{chapterInfo.ChapterPart}", ".X");
        }
    }
}
