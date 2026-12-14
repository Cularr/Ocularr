using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Identification
{
    public static class SeriesDistanceCalculator
    {
        private const int FirstWorkYearScale = 10;

        private static readonly Regex YearRegex = new(@"^(?<year>[0-9]{4})", RegexOptions.Compiled);

        public static Distance SeriesDistance(IReadOnlyList<LocalWorkEvidence> files, CandidateSeries candidate)
        {
            var dist = new Distance();
            var series = candidate.Series;

            AddSeriesId(dist, files, candidate);

            var titles = EvidenceTitles(files);

            if (titles.Count > 0 && candidate.Titles.Count > 0)
            {
                dist.Add("title", titles.Min(t => candidate.Titles.Min(c => Distance.StringDistance(t, c))));
            }

            var creators = files.SelectMany(f => f.Creators).Select(Distance.Clean).Where(c => c.Length > 0).Distinct().ToList();
            var candidateCreators = series.Creators?.SelectMany(c => new[] { c.Name, c.OriginalName }).Where(n => n.IsNotNullOrWhiteSpace()).SelectMany(NameVariants).ToHashSet() ?? new HashSet<string>();

            if (creators.Count > 0 && candidateCreators.Count > 0)
            {
                dist.Add("creators", 1.0 - ((double)creators.Count(candidateCreators.Contains) / creators.Count));
            }

            var candidatePublishers = series.GetPublisherNames().Select(Distance.Clean).Where(p => p.Length > 0).ToList();
            var publishers = files.SelectMany(f => new[] { f.Publisher, f.Imprint }).Where(p => p.IsNotNullOrWhiteSpace()).Select(Distance.Clean).Where(p => p.Length > 0 && candidatePublishers.Any(c => c.IsLatin() == p.IsLatin())).Distinct().ToList();

            if (publishers.Count > 0 && candidatePublishers.Count > 0)
            {
                dist.AddBool("publisher", !publishers.Any(p => candidatePublishers.Any(c => c == p || c.StartsWith(p) || p.StartsWith(c))));
            }

            AddYear(dist, files, series);

            var languages = files.Where(f => f.HasTags).Select(f => f.Language).Where(l => l.IsNotNullOrWhiteSpace()).Distinct().ToList();

            if (languages.Count > 0)
            {
                var candidateLanguages = candidate.Languages ?? new List<Languages.Language>();
                dist.AddBool("language", !languages.Any(l => candidateLanguages.Contains(IsoLanguages.Find(l)?.Language)));
            }

            if (candidate.MappedWorks != null)
            {
                AddWorks(dist, files, candidate.MappedWorks);
            }

            return dist;
        }

        public static int UnmatchedFiles(IReadOnlyList<LocalWorkEvidence> files, Dictionary<string, List<Work>> mappedWorks)
        {
            return files.Count(f => !(mappedWorks.TryGetValue(f.Path, out var works) && works.Count > 0) && !f.IsNumberless);
        }

        private static void AddWorks(Distance dist, IReadOnlyList<LocalWorkEvidence> files, Dictionary<string, List<Work>> mappedWorks)
        {
            var scored = files.Where(f => mappedWorks.TryGetValue(f.Path, out var works) && works.Count > 0)
                              .Select(f => WorkDistance(f, mappedWorks[f.Path]))
                              .ToList();
            var unmatched = UnmatchedFiles(files, mappedWorks);
            var compared = scored.Where(d => d.Penalties.Count > 0).Select(d => d.NormalizedDistance()).ToList();

            if (compared.Count > 0)
            {
                dist.Add("works", compared.Average());
            }

            if (unmatched > 0)
            {
                dist.Add("unmatched_works", (double)unmatched / (scored.Count + unmatched));
            }
        }

        public static Distance WorkDistance(LocalWorkEvidence file, List<Work> works)
        {
            var dist = new Distance();

            if (NumberDisagrees(file) is { } disagrees)
            {
                dist.AddBool("work_number", disagrees);
            }

            var local = LocalPageCount(file);
            var stored = StoredPageCount(works);

            if (local > 0 && stored > 0 && (file.FileInfo?.IsChapterPart != true || works.Any(w => w.EffectiveNumber.HasValue && w.EffectiveNumber.Value % 1 != 0)))
            {
                dist.AddRatio("page_count", Math.Abs(local.Value - stored) - Math.Max(4, stored * 0.03), Math.Max(20, stored * 0.15));
            }

            var workTitle = MatchedWorkTitle(file, works);

            if (workTitle != null)
            {
                dist.AddString("work_title", file.WorkTitle, workTitle);
            }

            var workYear = WorkYear(works);

            if (file.Year.HasValue && workYear.HasValue)
            {
                var diff = Math.Abs(file.Year.Value - workYear.Value);
                dist.Add("work_date", diff == 0 ? 0.0 : diff == 1 ? 0.5 : 1.0);
            }

            return dist;
        }

        public static bool CoverYearConflicts(LocalWorkEvidence file, List<Work> works, Series series)
        {
            var workYear = WorkYear(works);

            if (!file.Year.HasValue || !workYear.HasValue || Math.Abs(file.Year.Value - workYear.Value) <= 1)
            {
                return false;
            }

            var language = (file.Language.IsNotNullOrWhiteSpace() ? IsoLanguages.Find(file.Language)?.Language : null) ??
                           file.FileInfo?.Languages?.FirstOrDefault(l => l != Languages.Language.Unknown) ??
                           Languages.Language.English;

            return language == series.OriginalLanguage;
        }

        public static string MatchedWorkTitle(LocalWorkEvidence file, List<Work> works)
        {
            if (!ParserCommon.IsRealTitle(file.WorkTitle) || works.Count != 1)
            {
                return null;
            }

            return works[0].AllTitles.Where(ParserCommon.IsRealTitle).MinBy(t => Distance.StringDistance(file.WorkTitle, t));
        }

        public static int? LocalPageCount(LocalWorkEvidence file)
        {
            return file.PageCount ?? file.TagPageCount;
        }

        public static int StoredPageCount(List<Work> works)
        {
            return works.Count > 0 && works.All(w => w.PageCount > 0) ? works.Sum(w => w.PageCount.Value) : 0;
        }

        public static int? WorkYear(List<Work> works)
        {
            return works.Select(w => ParseYear(w.ReleaseDate) ?? w.ReleaseDateUtc?.Year).FirstOrDefault(y => y.HasValue);
        }

        public static List<string> EvidenceTitles(IReadOnlyList<LocalWorkEvidence> files)
        {
            var tagged = files.Where(f => f.HasTagSeries).SelectMany(f => f.AlternativeSeriesTitles.Prepend(f.SeriesTitle)).ToList();

            if (tagged.Count > 0)
            {
                return tagged.Distinct().ToList();
            }

            var parsed = files.SelectMany(ParsedTitles).Distinct().ToList();

            return parsed.Count > 0 ? parsed : files.Select(f => f.FolderTitle).Where(t => t.IsNotNullOrWhiteSpace()).Distinct().ToList();
        }

        public static IEnumerable<string> ParsedTitles(LocalWorkEvidence file)
        {
            return (file.FileInfo?.SeriesTitleInfo?.AllTitles ?? []).Prepend(file.ParsedTitle).Where(t => t.IsNotNullOrWhiteSpace());
        }

        public static double TitleDistance(IEnumerable<string> titles, IReadOnlyCollection<string> others)
        {
            return others.Count == 0 ? 1.0 : titles.Where(t => t.IsNotNullOrWhiteSpace()).Select(t => others.Min(o => Distance.StringDistance(t, o))).DefaultIfEmpty(1.0).Min();
        }

        public static bool LinkMatches(ExternalLink evidence, ExternalLink stored)
        {
            if (evidence.Name.IsNotNullOrWhiteSpace() && evidence.ExternalId.IsNotNullOrWhiteSpace() && stored.Name.IsNotNullOrWhiteSpace())
            {
                return SameSource(evidence.Name, stored.Name) && string.Equals(evidence.ExternalId.Trim(), stored.ExternalId?.Trim(), StringComparison.OrdinalIgnoreCase);
            }

            return evidence.Url.IsNotNullOrWhiteSpace() && stored.Url.IsNotNullOrWhiteSpace() &&
                   string.Equals(evidence.Url.Trim().TrimEnd('/'), stored.Url.Trim().TrimEnd('/'), StringComparison.OrdinalIgnoreCase);
        }

        private static void AddSeriesId(Distance dist, IReadOnlyList<LocalWorkEvidence> files, CandidateSeries candidate)
        {
            var agreement = candidate.IsbnMatch ? true : IdAgreement(files.SelectMany(f => f.Links), candidate) ?? IdAgreement(files.SelectMany(f => f.FolderLinks), candidate);

            if (agreement.HasValue)
            {
                dist.Add("series_id", agreement.Value ? 0.0 : 1.0);
            }
        }

        public static bool? IdAgreement(IEnumerable<ExternalLink> links, CandidateSeries candidate)
        {
            var list = links.ToList();

            if (list.Any(l => candidate.Links.Any(c => LinkMatches(l, c))))
            {
                return true;
            }

            return list.Any(l => candidate.Links.Any(c => l.Name.IsNotNullOrWhiteSpace() && c.Name.IsNotNullOrWhiteSpace() && l.ExternalId.IsNotNullOrWhiteSpace() && SameSource(l.Name, c.Name))) ? false : null;
        }

        public static int? StartYear(IReadOnlyList<LocalWorkEvidence> files)
        {
            return files.Select(f => f.SeriesStartYear).FirstOrDefault(y => y > 0) ?? files.Where(f => !f.HasTagSeries).Select(f => f.ParsedYear).FirstOrDefault(y => y > 0);
        }

        public static bool StartYearConflicts(IReadOnlyList<LocalWorkEvidence> files, Series series)
        {
            var startYear = StartYear(files);

            return startYear.HasValue && series.Year > 0 && Math.Abs(startYear.Value - series.Year) > 1;
        }

        private static void AddYear(Distance dist, IReadOnlyList<LocalWorkEvidence> files, Series series)
        {
            var startYear = StartYear(files);

            if (startYear.HasValue && series.Year > 0)
            {
                dist.AddRatio("year", Math.Abs(startYear.Value - series.Year), Math.Max(1, Math.Abs(DateTime.UtcNow.Year - series.Year)));
                return;
            }

            var released = files.FirstOrDefault(f => f.Year > 0 && IsFirstWork(f)) ?? files.FirstOrDefault(f => f.Year > 0);
            var releaseYear = released?.Year;
            var first = series.FirstReleased?.Year ?? (series.Year > 0 ? series.Year : (int?)null);

            if (releaseYear.HasValue && first.HasValue)
            {
                if (IsFirstWork(released))
                {
                    dist.AddRatio("year", Math.Abs(releaseYear.Value - first.Value), FirstWorkYearScale);
                    return;
                }

                var last = series.LastReleased?.Year ?? DateTime.UtcNow.Year;
                var diff = releaseYear < first ? first.Value - releaseYear.Value : releaseYear > last ? releaseYear.Value - last : 0;

                dist.AddRatio("year", diff, Math.Max(1, Math.Abs(DateTime.UtcNow.Year - first.Value)));
            }
        }

        private static bool IsFirstWork(LocalWorkEvidence file)
        {
            var info = file.FileInfo;

            if (info == null || file.Volume is > 1)
            {
                return file.Volume == 1;
            }

            var volumes = info.VolumeNumbers.Where(v => v > 0).ToList();
            var chapters = info.ChapterNumbers?.Length > 0 ? info.ChapterNumbers : info.AbsoluteChapterNumbers;
            var hasChapters = chapters is { Length: > 0 };
            var firstChapter = chapters?.Length == 1 && chapters[0] == 1;

            if (volumes.Count > 0)
            {
                return volumes.Count == 1 && volumes[0] == 1 && (!hasChapters || firstChapter);
            }

            return hasChapters ? firstChapter : file.Volume == 1;
        }

        private static bool? NumberDisagrees(LocalWorkEvidence file)
        {
            var info = file.HasOverrides() ? file.FileInfo?.JsonClone().ApplyOverrides(file) : file.FileInfo;

            if (info == null)
            {
                return null;
            }

            var chapters = info.ChapterNumbers?.Length > 0 || info.AbsoluteChapterNumbers?.Length > 0;

            if (file.Volume >= 0 && info.VolumeNumbers.Count > 0 && !chapters)
            {
                return !info.VolumeNumbers.Contains(file.Volume.Value);
            }

            if (Parser.Parser.TryParseTagNumber(file.Number, out var number) && chapters)
            {
                return !info.GetTagNumbers().Contains(number);
            }

            return null;
        }

        private static int? ParseYear(string date)
        {
            var match = date == null ? null : YearRegex.Match(date);

            return match is { Success: true } ? int.Parse(match.Groups["year"].Value, CultureInfo.InvariantCulture) : null;
        }

        private static IEnumerable<string> NameVariants(string name)
        {
            var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            yield return Distance.Clean(name);

            if (parts.Length > 1)
            {
                yield return Distance.Clean(string.Join(" ", parts.Reverse()));
            }
        }

        private static bool SameSource(string a, string b)
        {
            return string.Equals(a.Replace(" ", string.Empty), b.Replace(" ", string.Empty), StringComparison.OrdinalIgnoreCase);
        }
    }
}
