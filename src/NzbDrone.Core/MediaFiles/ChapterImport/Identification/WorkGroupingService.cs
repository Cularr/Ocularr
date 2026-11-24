using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Identification
{
    public interface IWorkGroupingService
    {
        List<LocalSeriesGroup> GroupFiles(List<LocalWorkEvidence> files);
    }

    public class WorkGroupingService : IWorkGroupingService
    {
        private const double FolderThreshold = 0.75;
        private const double TitleFuzz = 0.9;
        private const string IdPrefix = "id:";
        private const string TitlePrefix = "title:";

        private readonly Logger _logger;

        public WorkGroupingService(Logger logger)
        {
            _logger = logger;
        }

        public List<LocalSeriesGroup> GroupFiles(List<LocalWorkEvidence> files)
        {
            var keyed = new List<KeyedEvidence>();

            foreach (var folder in files.GroupBy(f => Path.GetDirectoryName(f.Path) ?? string.Empty))
            {
                keyed.AddRange(GroupFolder(folder.ToList()));
            }

            var groups = keyed.GroupBy(k => k.Key)
                              .Select(g => new LocalSeriesGroup(g.Key, g.Select(k => k.File).ToList()))
                              .ToList();

            groups = MergeTitlesIntoIds(groups);

            _logger.Debug("Grouped {0} files into {1} series groups", files.Count, groups.Count);

            return groups;
        }

        public static string SeriesKey(LocalWorkEvidence file)
        {
            var link = file.Links.Where(l => l.Name.IsNotNullOrWhiteSpace() && l.ExternalId.IsNotNullOrWhiteSpace())
                                 .Select(l => $"{IdPrefix}{l.Name.Replace(" ", string.Empty).ToLowerInvariant()}:{l.ExternalId.Trim().ToLowerInvariant()}")
                                 .OrderBy(k => k, StringComparer.Ordinal)
                                 .FirstOrDefault();

            if (link != null)
            {
                return link;
            }

            if (file.HasTagSeries)
            {
                return TitleKey(file.SeriesTitle, file.SeriesStartYear);
            }

            if (file.IsNumberless)
            {
                return "file:" + file.Path;
            }

            if (file.ParsedTitle.IsNotNullOrWhiteSpace())
            {
                return TitleKey(file.ParsedTitle, file.ParsedYear);
            }

            return file.FolderTitle.IsNotNullOrWhiteSpace() ? TitleKey(file.FolderTitle, null) : "file:" + file.Path;
        }

        private static IEnumerable<KeyedEvidence> GroupFolder(List<LocalWorkEvidence> files)
        {
            var keyed = files.Select(f => new KeyedEvidence(SeriesKey(f), f)).ToList();
            var majority = keyed.GroupBy(k => k.Key).OrderByDescending(g => g.Count()).First();

            if (majority.Count() < FolderThreshold * keyed.Count)
            {
                return keyed;
            }

            var majorityTitles = majority.Select(k => k.File.HasTagSeries ? TitleKey(k.File.SeriesTitle, null) : k.Key).Distinct().ToList();
            var majorityYears = majority.Select(k => k.File.SeriesStartYear ?? k.File.ParsedYear).Where(y => y > 0).ToHashSet();

            return keyed.Select(k => IsClose(k, majorityTitles, majorityYears) ? new KeyedEvidence(majority.Key, k.File) : k);
        }

        private static bool IsClose(KeyedEvidence keyed, List<string> titles, HashSet<int?> years)
        {
            if (!keyed.Key.StartsWith(TitlePrefix) || keyed.File.HasTagSeries || (keyed.File.ParsedYear > 0 && years.Count > 0 && !years.Contains(keyed.File.ParsedYear)))
            {
                return false;
            }

            var title = keyed.Key[TitlePrefix.Length..];

            return titles.Where(t => t.StartsWith(TitlePrefix)).Any(t => t[TitlePrefix.Length..].LevenshteinCoefficient(title) >= TitleFuzz);
        }

        private static List<LocalSeriesGroup> MergeTitlesIntoIds(List<LocalSeriesGroup> groups)
        {
            var claims = groups.Where(g => g.Key.StartsWith(IdPrefix))
                               .SelectMany(g => g.Files.Where(f => f.HasTagSeries).SelectMany(f => new[] { TitleKey(f.SeriesTitle, null), TitleKey(f.SeriesTitle, f.SeriesStartYear) }).Select(t => new { Title = t, Group = g }))
                               .Distinct()
                               .GroupBy(c => c.Title)
                               .Where(c => c.Count() == 1)
                               .ToDictionary(c => c.Key, c => c.Single().Group);

            var merged = new List<LocalSeriesGroup>();

            foreach (var group in groups)
            {
                if (!group.Key.StartsWith(IdPrefix) && claims.TryGetValue(group.Key, out var target))
                {
                    target.Files.AddRange(group.Files);
                    continue;
                }

                merged.Add(group);
            }

            return merged;
        }

        private static string TitleKey(string title, int? year)
        {
            var clean = title.CleanSeriesTitle();

            return year > 0 ? $"{TitlePrefix}{clean}:{year}" : TitlePrefix + clean;
        }

        private sealed record KeyedEvidence(string Key, LocalWorkEvidence File);
    }
}
