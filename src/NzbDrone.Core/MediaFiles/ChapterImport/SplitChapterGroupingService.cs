using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport
{
    public interface ISplitChapterGroupingService
    {
        List<SplitChapterGroup> GroupSplitChapters(List<LocalWork> localWorks);
        bool ValidateSplitGroup(SplitChapterGroup group, IReadOnlyCollection<int> existingParts = null);
        List<ImportDecision> AllowCompleteSets(List<ImportDecision> decisions);
    }

    public class SplitChapterGroup
    {
        public decimal ChapterNumber { get; set; }
        public int? VolumeNumber { get; set; }
        public string ReleaseGroup { get; set; }
        public string NamingPattern { get; set; }
        public int? ExpectedTotal { get; set; }
        public List<LocalWork> Parts { get; } = [];

        public bool IsComplete => Parts.Select(p => SplitChapterGroupingService.GetChapterInfo(p)?.SplitPart).Where(p => p.HasValue).Distinct().Count() == Parts.Count &&
                                  SplitChapterValidator.IsCompleteSplit(Parts.Select(p => SplitChapterGroupingService.GetChapterInfo(p)?.SplitPart),
                                                                        Parts.Select(p => SplitChapterGroupingService.GetChapterInfo(p)?.SplitTotal).Append(ExpectedTotal));

        public bool HasConflictingTotals => Parts.Select(p => SplitChapterGroupingService.GetChapterInfo(p)?.SplitTotal).Where(t => t.HasValue).Distinct().Count() > 1;

        public bool HasAllPartsFromSameSource => SplitChapterValidator.AreFromSameSource(Parts.Select(p => p.ReleaseGroup));

        public List<int> GetMissingParts(IReadOnlyCollection<int> existingParts = null)
        {
            if (!ExpectedTotal.HasValue)
            {
                return [];
            }

            var presentParts = new HashSet<int>(existingParts ?? []);

            foreach (var part in Parts)
            {
                if (SplitChapterGroupingService.GetChapterInfo(part)?.SplitPart is { } splitPart)
                {
                    presentParts.Add(splitPart);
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

    public class SplitChapterGroupingService : ISplitChapterGroupingService
    {
        private readonly Logger _logger;

        public SplitChapterGroupingService(Logger logger)
        {
            _logger = logger;
        }

        public List<SplitChapterGroup> GroupSplitChapters(List<LocalWork> localWorks)
        {
            var groups = new Dictionary<string, SplitChapterGroup>();

            foreach (var localWork in localWorks)
            {
                var chapterInfo = GetChapterInfo(localWork);

                if (chapterInfo is not { IsSplitChapter: true, SplitPart: not null } ||
                    !SplitChapterValidator.IsSupportedSplit(chapterInfo.SplitPart, chapterInfo.SplitTotal))
                {
                    continue;
                }

                var groupKey = GetGroupKey(localWork, chapterInfo);

                if (!groups.TryGetValue(groupKey, out var group))
                {
                    group = new SplitChapterGroup
                    {
                        ChapterNumber = GetChapterNumber(chapterInfo),
                        VolumeNumber = chapterInfo.VolumeNumbers.Any() ? chapterInfo.VolumeNumbers.First() : null,
                        ReleaseGroup = localWork.ReleaseGroup ?? chapterInfo.ReleaseGroup,
                        NamingPattern = ExtractNamingPattern(chapterInfo),
                        ExpectedTotal = chapterInfo.SplitTotal
                    };
                    groups[groupKey] = group;
                }

                // Update expected total if we find it in a later part
                group.ExpectedTotal ??= chapterInfo.SplitTotal;
                group.Parts.Add(localWork);
            }

            foreach (var group in groups.Values)
            {
                group.Parts.Sort((a, b) =>
                    (GetChapterInfo(a)?.SplitPart ?? 0).CompareTo(GetChapterInfo(b)?.SplitPart ?? 0));
            }

            return [.. groups.Values];
        }

        public List<ImportDecision> AllowCompleteSets(List<ImportDecision> decisions)
        {
            var completeParts = GroupSplitChapters(decisions.Where(d => d.LocalWork != null).Select(d => d.LocalWork).ToList())
                                .Where(g => g.IsComplete)
                                .SelectMany(g => g.Parts)
                                .Select(p => p.Path)
                                .ToHashSet();

            return decisions.Select(d => d.LocalWork != null && completeParts.Contains(d.LocalWork.Path)
                    ? new ImportDecision(d.LocalWork, d.Rejections.Where(r => r.Reason is not (ImportRejectionReason.SplitChapterDuplicate or ImportRejectionReason.SplitChapterReleaseGroupMismatch or ImportRejectionReason.SplitChapterIncompatible)).ToArray())
                    : d)
                .ToList();
        }

        public bool ValidateSplitGroup(SplitChapterGroup group, IReadOnlyCollection<int> existingParts = null)
        {
            if (group.Parts.Count == 0)
            {
                _logger.Debug("Split group has no parts");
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
                    _logger.Warn("Split chapter group has parts from different release groups: {0}, {1}", firstReleaseGroup, releaseGroup);
                    return false;
                }
            }

            var seenParts = new HashSet<int>();

            foreach (var part in group.Parts)
            {
                if (GetChapterInfo(part)?.SplitPart is { } splitPart && !seenParts.Add(splitPart))
                {
                    _logger.Warn("Split chapter group has duplicate part number: {0}", splitPart);
                    return false;
                }
            }

            if (group.HasConflictingTotals)
            {
                _logger.Warn("Split chapter group has parts with different totals");
                return false;
            }

            if (group.ExpectedTotal > SplitChapterValidator.MaxSplitParts)
            {
                _logger.Warn("Split chapter group has {0} parts, at most {1} are supported", group.ExpectedTotal.Value, SplitChapterValidator.MaxSplitParts);
                return false;
            }

            if (group.ExpectedTotal.HasValue && group.Parts.Any(p => GetChapterInfo(p)?.SplitPart > group.ExpectedTotal))
            {
                _logger.Warn("Split chapter group has parts beyond its total of {0}", group.ExpectedTotal.Value);
                return false;
            }

            if (!group.ExpectedTotal.HasValue &&
                group.Parts.Select(p => GetChapterInfo(p)?.SplitPart).Where(p => p.HasValue).Select(p => p.Value).Concat(existingParts ?? []).Distinct().Count() < 2)
            {
                _logger.Debug("Split chapter part without a total needs another part to be trusted");
                return false;
            }

            return true;
        }

        public static ParsedWorkInfo GetChapterInfo(LocalWork localWork)
        {
            return localWork.SplitChapterInfo;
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
                .Replace($"Part {chapterInfo.SplitPart}", "Part X")
                .Replace($"{chapterInfo.SplitPart}/{chapterInfo.SplitTotal}", "X/Y")
                .Replace($".{chapterInfo.SplitPart}", ".X");
        }
    }
}
