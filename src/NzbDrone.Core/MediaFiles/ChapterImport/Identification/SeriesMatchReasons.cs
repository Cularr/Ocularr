using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Identification
{
    public static class SeriesMatchReasons
    {
        public static List<string> Describe(LocalSeriesGroup group)
        {
            var distance = group.Distance;
            var candidate = group.Candidate;
            var series = candidate.Series;

            return distance.Penalties.Keys
                           .Where(k => distance.MaxPenalty(k) > 0)
                           .OrderByDescending(distance.WeightedPenalty)
                           .Select(key => key switch
                           {
                               "series_id" => "ids point to a different series",
                               "title" => $"title {SeriesDistanceCalculator.EvidenceTitles(group.Files).FirstOrDefault()} vs {series.Title}",
                               "creators" => $"creators {string.Join(", ", group.Files.SelectMany(f => f.Creators).Distinct().Take(3))} vs {string.Join(", ", series.Creators.Select(c => c.Name).Take(3))}",
                               "publisher" => $"publisher {group.Files.Select(f => f.Publisher ?? f.Imprint).FirstOrDefault(p => p.IsNotNullOrWhiteSpace())} vs {series.GetMainPublisher()}",
                               "year" => $"year {group.Files.Select(f => f.SeriesStartYear ?? f.ParsedYear ?? f.Year).FirstOrDefault(y => y > 0)} vs {series.Year}",
                               "language" => $"language {group.Files.Select(f => f.Language).FirstOrDefault(l => l.IsNotNullOrWhiteSpace())} vs {series.OriginalLanguage.Name}",
                               "unmatched_works" => $"{SeriesDistanceCalculator.UnmatchedFiles(group.Files, candidate.MappedWorks)} files match no work",
                               "works" => DescribeWorks(group),
                               _ => key.Replace('_', ' ')
                           })
                           .Where(r => r != null)
                           .ToList();
        }

        private static string DescribeWorks(LocalSeriesGroup group)
        {
            var worst = group.WorkDistances.OrderByDescending(w => w.Value.NormalizedDistance()).FirstOrDefault();

            return worst.Value == null || worst.Value.NormalizedDistance() <= 0 ? null : DescribeWork(group, worst.Key);
        }

        public static string DescribeWork(LocalSeriesGroup group, string path)
        {
            var distance = group.WorkDistances[path];
            var file = group.Files.First(f => f.Path == path);
            var works = group.Candidate.MappedWorks[path];
            var key = distance.Penalties.Keys.OrderByDescending(distance.WeightedPenalty).First();

            return key switch
            {
                "page_count" => $"page count {SeriesDistanceCalculator.LocalPageCount(file)} vs {SeriesDistanceCalculator.StoredPageCount(works)}",
                "work_number" => $"number {file.Number ?? file.Volume?.ToString()} in tags vs file name",
                "work_title" => $"work title {file.WorkTitle} vs {SeriesDistanceCalculator.MatchedWorkTitle(file, works)}",
                "work_date" => DescribeWorkDate(file, works),
                _ => key.Replace('_', ' ')
            };
        }

        public static string CoverYearConflict(LocalSeriesGroup group, string path)
        {
            var file = group.Files.FirstOrDefault(f => f.Path == path);

            if (file == null || group.Candidate?.MappedWorks == null || !group.Candidate.MappedWorks.TryGetValue(path, out var works) || works.Count == 0)
            {
                return null;
            }

            return SeriesDistanceCalculator.CoverYearConflicts(file, works, group.Candidate.Series) ? DescribeWorkDate(file, works) : null;
        }

        private static string DescribeWorkDate(LocalWorkEvidence file, List<Work> works)
        {
            return $"release year {file.Year} vs {SeriesDistanceCalculator.WorkYear(works)}";
        }

        public static Dictionary<string, Distance> WorkDistances(LocalSeriesGroup group)
        {
            var mapped = group.Candidate?.MappedWorks ?? new Dictionary<string, List<Work>>();

            return group.Files.Where(f => mapped.TryGetValue(f.Path, out var works) && works.Count > 0)
                        .ToDictionary(f => f.Path, f => SeriesDistanceCalculator.WorkDistance(f, mapped[f.Path]));
        }
    }
}
