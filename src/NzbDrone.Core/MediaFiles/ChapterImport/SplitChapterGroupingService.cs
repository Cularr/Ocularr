using System.Collections.Generic;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport
{
    public interface ISplitChapterGroupingService
    {
        List<SplitChapterGroup> GroupSplitChapters(List<LocalChapter> localChapters);
        bool ValidateSplitGroup(SplitChapterGroup group);
    }

    public class SplitChapterGroup
    {
        public int ChapterNumber { get; set; }
        public int? VolumeNumber { get; set; }
        public string ReleaseGroup { get; set; }
        public string NamingPattern { get; set; }
        public int? ExpectedTotal { get; set; }
        public List<LocalChapter> Parts { get; } = [];

        public bool IsComplete => ExpectedTotal.HasValue && Parts.Count == ExpectedTotal.Value;

        public bool HasAllPartsFromSameSource
        {
            get
            {
                string firstGroup = null;
                foreach (var part in Parts)
                {
                    if (firstGroup == null)
                    {
                        firstGroup = part.ReleaseGroup;
                    }
                    else if (part.ReleaseGroup != firstGroup)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public List<int> GetMissingParts()
        {
            if (!ExpectedTotal.HasValue)
            {
                return [];
            }

            var existingParts = new HashSet<int>();
            foreach (var part in Parts)
            {
                if (part.FileChapterInfo?.SplitPart is { } splitPart)
                {
                    existingParts.Add(splitPart);
                }
            }

            var missing = new List<int>();

            for (var i = 1; i <= ExpectedTotal.Value; i++)
            {
                if (!existingParts.Contains(i))
                {
                    missing.Add(i);
                }
            }

            return missing;
        }
    }

    public class SplitChapterGroupingService(Logger logger) : ISplitChapterGroupingService
    {
        public List<SplitChapterGroup> GroupSplitChapters(List<LocalChapter> localChapters)
        {
            var groups = new Dictionary<string, SplitChapterGroup>();

            foreach (var localChapter in localChapters)
            {
                var chapterInfo = localChapter.FileChapterInfo ?? localChapter.FolderChapterInfo ?? localChapter.DownloadClientChapterInfo;

                if (chapterInfo is not { IsSplitChapter: true })
                {
                    continue;
                }

                var groupKey = GetGroupKey(localChapter, chapterInfo);

                if (!groups.TryGetValue(groupKey, out var group))
                {
                    group = new SplitChapterGroup
                    {
                        ChapterNumber = GetChapterNumber(chapterInfo),
                        VolumeNumber = chapterInfo.VolumeNumber,
                        ReleaseGroup = localChapter.ReleaseGroup ?? chapterInfo.ReleaseGroup,
                        NamingPattern = ExtractNamingPattern(chapterInfo),
                        ExpectedTotal = chapterInfo.SplitTotal
                    };
                    groups[groupKey] = group;
                }

                // Update expected total if we find it in a later part
                group.ExpectedTotal ??= chapterInfo.SplitTotal;
                group.Parts.Add(localChapter);
            }

            foreach (var group in groups.Values)
            {
                group.Parts.Sort((a, b) =>
                    (a.FileChapterInfo?.SplitPart ?? 0).CompareTo(b.FileChapterInfo?.SplitPart ?? 0));
            }

            return [.. groups.Values];
        }

        public bool ValidateSplitGroup(SplitChapterGroup group)
        {
            if (group.Parts.Count == 0)
            {
                logger.Debug("Split group has no parts");
                return false;
            }

            string firstReleaseGroup = null;
            var foundFirst = false;

            foreach (var part in group.Parts)
            {
                var releaseGroup = part.ReleaseGroup ?? part.FileChapterInfo?.ReleaseGroup;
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
                    logger.Warn("Split chapter group has parts from different release groups: {0}, {1}", firstReleaseGroup, releaseGroup);
                    return false;
                }
            }

            var seenParts = new HashSet<int>();

            foreach (var part in group.Parts)
            {
                if (part.FileChapterInfo?.SplitPart is { } splitPart && !seenParts.Add(splitPart))
                {
                    logger.Warn("Split chapter group has duplicate part number: {0}", splitPart);
                    return false;
                }
            }

            if (group.ExpectedTotal.HasValue && group.Parts.Count < group.ExpectedTotal.Value)
            {
                logger.Warn("Split chapter group is incomplete: {0}/{1} parts present", group.Parts.Count, group.ExpectedTotal.Value);
                return false;
            }

            return true;
        }

        private static string GetGroupKey(LocalChapter localChapter, ParsedChapterInfo chapterInfo)
        {
            var chapterNum = GetChapterNumber(chapterInfo);
            var volumeNum = chapterInfo.VolumeNumber;
            var releaseGroup = localChapter.ReleaseGroup ?? chapterInfo.ReleaseGroup ?? "unknown";
            var seriesId = localChapter.Series?.Id ?? 0;

            return $"{seriesId}_{volumeNum}_{chapterNum}_{releaseGroup}";
        }

        private static int GetChapterNumber(ParsedChapterInfo chapterInfo)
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

        private static string ExtractNamingPattern(ParsedChapterInfo chapterInfo)
        {
            var title = chapterInfo.ReleaseTitle ?? string.Empty;
            return title
                .Replace($"Part {chapterInfo.SplitPart}", "Part X")
                .Replace($"{chapterInfo.SplitPart}/{chapterInfo.SplitTotal}", "X/Y")
                .Replace($".{chapterInfo.SplitPart}", ".X");
        }
    }
}
