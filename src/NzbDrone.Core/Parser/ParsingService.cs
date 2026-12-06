using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Parser
{
    public interface IParsingService
    {
        Series GetSeries(string title);
        FindSeriesResult GetSeriesMatch(string title);
        RemoteWork Map(ParsedWorkInfo parsedWorkInfo, Guid foreignSeriesId, SearchCriteriaBase searchCriteria = null, Dictionary<string, string> externalIds = null);
        RemoteWork Map(ParsedWorkInfo parsedWorkInfo, Series series);
        RemoteWork Map(ParsedWorkInfo parsedWorkInfo, int seriesId, IEnumerable<int> workIds);
        List<Work> GetWorks(ParsedWorkInfo parsedWorkInfo, Series series);
        List<Work> GetWorks(ParsedWorkInfo parsedWorkInfo, Series series, SeriesWorks seriesWorks);
        ParsedWorkInfo ParseSpecialChapterTitle(ParsedWorkInfo parsedWorkInfo, string releaseTitle, Guid foreignSeriesId, SearchCriteriaBase searchCriteria = null, Dictionary<string, string> externalIds = null);
        ParsedWorkInfo ParseSpecialChapterTitle(ParsedWorkInfo parsedWorkInfo, string releaseTitle, Series series);
    }

    public class ParsingService : IParsingService
    {
        private readonly IWorkService _workService;
        private readonly ISeriesService _seriesService;
        private readonly ISeriesExternalLinkService _seriesExternalLinkService;
        private readonly IAlternativeTitleService _alternativeTitleService;
        private readonly ConditionalWeakTable<ParsedWorkInfo, NamedSeries> _namedSeries = new();
        private readonly Logger _logger;

        public ParsingService(IWorkService workService,
                              ISeriesService seriesService,
                              ISeriesExternalLinkService seriesExternalLinkService,
                              IAlternativeTitleService alternativeTitleService,
                              Logger logger)
        {
            _workService = workService;
            _seriesService = seriesService;
            _seriesExternalLinkService = seriesExternalLinkService;
            _alternativeTitleService = alternativeTitleService;
            _logger = logger;
        }

        public List<Work> GetWorks(ParsedWorkInfo parsedWorkInfo, Series series)
        {
            return GetWorks(parsedWorkInfo, series, _workService.GetSeriesWorks(series.Id));
        }

        public List<Work> GetWorks(ParsedWorkInfo parsedWorkInfo, Series series, SeriesWorks seriesWorks)
        {
            return GetWorks(parsedWorkInfo, series, seriesWorks ?? _workService.GetSeriesWorks(series.Id), null);
        }

        private List<Work> GetWorks(ParsedWorkInfo parsedWorkInfo, Series series, SeriesWorks seriesWorks, List<Work> searchWorks)
        {
            if (parsedWorkInfo.WorkId.HasValue)
            {
                return GetTitleWorks(seriesWorks, series, parsedWorkInfo, searchWorks);
            }

            if (parsedWorkInfo.IssueLabel.IsNotNullOrWhiteSpace())
            {
                var labelWorks = GetLabelWorks(seriesWorks, series, parsedWorkInfo, parsedWorkInfo.IssueLabel, searchWorks);

                return labelWorks.Any() || !parsedWorkInfo.IsChronological ? labelWorks : GetChronologicalWorks(seriesWorks, series, parsedWorkInfo, searchWorks);
            }

            if (parsedWorkInfo.AbsoluteChapterNumbers.Any())
            {
                var absoluteWorks = GetChapterWorks(seriesWorks, series, parsedWorkInfo, parsedWorkInfo.AbsoluteChapterNumbers.Distinct().Order().ToList(), searchWorks, parsedWorkInfo.VolumeNumbers.FirstOrDefault());

                if (absoluteWorks.Any() || parsedWorkInfo.ChapterNumbers.Empty())
                {
                    return absoluteWorks;
                }
            }

            if (parsedWorkInfo.ChapterNumbers.Any())
            {
                var chapterWorks = GetChapterWorks(seriesWorks, series, parsedWorkInfo, parsedWorkInfo.ChapterNumbers.Distinct().Order().ToList(), searchWorks, parsedWorkInfo.VolumeNumbers.FirstOrDefault());

                if (chapterWorks.Empty() && parsedWorkInfo.IsVolumeTitle && series.SeriesType == SeriesType.OneShot)
                {
                    return GetOneShotWorks(seriesWorks, series, parsedWorkInfo);
                }

                return chapterWorks.Empty() && parsedWorkInfo.NumberedSpecial ? GetSpecialVolumes(seriesWorks, series, parsedWorkInfo) : chapterWorks;
            }

            if (parsedWorkInfo.IsChronological)
            {
                return GetChronologicalWorks(seriesWorks, series, parsedWorkInfo, searchWorks);
            }

            if (parsedWorkInfo.IsVolumeTitle && series.SeriesType == SeriesType.OneShot)
            {
                return GetOneShotWorks(seriesWorks, series, parsedWorkInfo);
            }

            if (parsedWorkInfo.FullVolume)
            {
                var volumes = parsedWorkInfo.VolumeNumbers
                    .Select(v => PickWork(seriesWorks, series, parsedWorkInfo, GetEditionVolumes(seriesWorks, parsedWorkInfo, seriesWorks.Works.Where(w => w.Kind == WorkKind.Volume && w.MatchesNumber(v)).ToList())))
                    .Where(w => w != null)
                    .ToList();

                var works = (GetOmnibus(seriesWorks, series, parsedWorkInfo, volumes) ??
                             (volumes.Count == parsedWorkInfo.VolumeNumbers.Count ? volumes : new List<Work>()))
                    .DistinctBy(w => w.Id)
                    .ToList();

                if (works.Any() && parsedWorkInfo.PackChapterNumbers.Any())
                {
                    var covered = seriesWorks.GetCoveredIds(works);

                    works.AddRange(GetChapterWorks(seriesWorks, series, parsedWorkInfo, GetPackChapterNumbers(seriesWorks, parsedWorkInfo), searchWorks, 0)
                        .Where(c => !covered.Contains(c.Id)));
                }

                return works;
            }

            return new List<Work>();
        }

        private static HashSet<int> GetSpecialVolumeChapterIds(SeriesWorks seriesWorks)
        {
            return seriesWorks.GetCoveredIds(seriesWorks.Works.Where(w => w.Kind == WorkKind.Volume && w.VolumeNumber == 0));
        }

        private List<Work> GetSpecialVolumes(SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo)
        {
            if (parsedWorkInfo.ChapterNumbers.Length == 1 && parsedWorkInfo.IsDecimalSplit && parsedWorkInfo.SplitPartNumber is { } splitPart && splitPart is >= 1 and <= SplitChapterValidator.MaxSplitParts)
            {
                var decimalNumber = parsedWorkInfo.ChapterNumbers[0] + (splitPart / 10m);
                var decimalVolume = PickSpecialVolume(seriesWorks, series, parsedWorkInfo, decimalNumber);

                if (decimalVolume != null)
                {
                    parsedWorkInfo.ChapterNumbers = [decimalNumber];
                    parsedWorkInfo.IsSplitChapter = false;
                    parsedWorkInfo.IsDecimalSplit = false;
                    parsedWorkInfo.SplitPart = null;
                    parsedWorkInfo.SplitTotal = null;

                    return [decimalVolume];
                }
            }

            return parsedWorkInfo.ChapterNumbers
                .Distinct()
                .Select(n => PickSpecialVolume(seriesWorks, series, parsedWorkInfo, n))
                .Where(w => w != null)
                .ToList();
        }

        private Work PickSpecialVolume(SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo, decimal number)
        {
            return PickWork(seriesWorks, series, parsedWorkInfo, GetEditionVolumes(seriesWorks, parsedWorkInfo, seriesWorks.Works.Where(w => w.Kind == WorkKind.Volume && w.VolumeNumber == 0 && w.MatchesNumber(number)).ToList()));
        }

        private List<Work> GetTitleWorks(SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo, List<Work> searchWorks)
        {
            var matched = seriesWorks.Works.SingleOrDefault(w => w.Id == parsedWorkInfo.WorkId);

            if (matched == null)
            {
                return new List<Work>();
            }

            var candidates = seriesWorks.Works.Where(w => w.Kind == matched.Kind && w.CountType == matched.CountType && !w.HasNumber && string.Equals(w.Title, matched.Title, StringComparison.InvariantCultureIgnoreCase)).ToList();

            if (parsedWorkInfo.FullVolume)
            {
                candidates = GetEditionVolumes(seriesWorks, parsedWorkInfo, candidates);
            }

            var searched = searchWorks?.Where(w => candidates.Any(c => c.Id == w.Id)).ToList();
            var work = PickSearchedWork(seriesWorks, series, parsedWorkInfo, candidates, searched?.Count == 1 ? searched[0] : null);

            return work == null ? new List<Work>() : new List<Work> { work };
        }

        private List<Work> GetLabelWorks(SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo, string label, List<Work> searchWorks)
        {
            var candidates = seriesWorks.Works.Where(w => (w.Kind == WorkKind.Volume) == parsedWorkInfo.FullVolume && w.MatchesLabel(label)).ToList();

            if (parsedWorkInfo.FullVolume)
            {
                candidates = GetEditionVolumes(seriesWorks, parsedWorkInfo, candidates);
            }

            var volumeNumber = parsedWorkInfo.VolumeNumbers.FirstOrDefault();
            var searched = searchWorks?.Where(w => candidates.Any(c => c.Id == w.Id) && (parsedWorkInfo.FullVolume || volumeNumber is not > 0 || w.VolumeNumber == volumeNumber)).ToList();

            var work = PickSearchedWork(seriesWorks, series, parsedWorkInfo, candidates, searched?.Count == 1 ? searched[0] : null);

            return work == null ? new List<Work>() : new List<Work> { work };
        }

        private static List<decimal> GetPackChapterNumbers(SeriesWorks seriesWorks, ParsedWorkInfo parsedWorkInfo)
        {
            return seriesWorks.Works
                .Where(w => w.Kind == WorkKind.Chapter && w.CountType == WorkCountType.Main && w.EffectiveNumber.HasValue && parsedWorkInfo.PackSpans(w.EffectiveNumber.Value))
                .Select(w => w.EffectiveNumber.Value)
                .Concat(parsedWorkInfo.PackChapterNumbers)
                .Distinct()
                .Order()
                .ToList();
        }

        private static List<Work> GetEditionVolumes(SeriesWorks seriesWorks, ParsedWorkInfo parsedWorkInfo, List<Work> candidates)
        {
            var collected = candidates.Where(w => seriesWorks.GetCollections(w).Any(c => c.EditionName.IsNotNullOrWhiteSpace() && Parser.CollectedEditionRegex().IsMatch(c.EditionName))).ToList();

            var preferred = parsedWorkInfo.CollectedEdition ? collected : candidates.Except(collected).ToList();
            var colored = preferred.Where(w => IsColoredEdition(seriesWorks, w)).ToList();
            var regular = preferred.Except(colored).ToList();

            if (parsedWorkInfo.ColoredEdition && colored.Any())
            {
                var releaseLanguages = parsedWorkInfo.Languages.Where(l => l != Language.Unknown).ToList();
                bool InReleaseLanguage(Work work) => seriesWorks.GetCollections(work).Any(c => releaseLanguages.Contains(c.GetLanguage()));

                if (releaseLanguages.Empty() || colored.Any(InReleaseLanguage) || !regular.Any(InReleaseLanguage))
                {
                    return colored;
                }
            }

            return regular;
        }

        private static bool IsColoredEdition(SeriesWorks seriesWorks, Work work)
        {
            return seriesWorks.GetCollections(work).Any(c => c.EditionName.IsNotNullOrWhiteSpace() && Parser.ColoredEditionRegex().IsMatch(c.EditionName));
        }

        private List<Work> GetOneShotWorks(SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo)
        {
            var main = seriesWorks.Works.Where(w => w.CountType == WorkCountType.Main).ToList();
            var candidates = main.Any(w => w.Kind == WorkKind.Volume)
                ? GetEditionVolumes(seriesWorks, parsedWorkInfo, main.Where(w => w.Kind == WorkKind.Volume).ToList())
                : main.Where(w => w.Kind == WorkKind.Chapter).ToList();

            if (candidates.Select(w => w.Number).Distinct().Count() != 1)
            {
                return new List<Work>();
            }

            return new List<Work> { PickWork(seriesWorks, series, parsedWorkInfo, candidates) };
        }

        private List<Work> GetChronologicalWorks(SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo, List<Work> searchWorks)
        {
            var releaseDate = parsedWorkInfo.ReleaseDate;
            var inMonth = releaseDate.Length == 7 && !seriesWorks.Works.Any(w => IsChronologicalWork(w) && w.ReleaseDate == releaseDate);
            bool OnReleaseDate(Work w) => IsChronologicalWork(w) && (w.ReleaseDate == releaseDate || (inMonth && w.ReleaseDate?.Length == 10 && w.ReleaseDate.StartsWith(releaseDate + "-")));

            var candidates = seriesWorks.Works.Where(OnReleaseDate).ToList();

            if (candidates.Empty() && inMonth && parsedWorkInfo.IssueLabel.IsNullOrWhiteSpace())
            {
                return GetMonthWorks(seriesWorks, series, parsedWorkInfo, searchWorks);
            }

            var searched = searchWorks?.Where(OnReleaseDate).ToList();

            if (searched?.Count == 1)
            {
                return [PickSearchedWork(seriesWorks, series, parsedWorkInfo, candidates.Where(w => w.Number == searched[0].Number).ToList(), searched[0])];
            }

            var works = GetPreferredEdition(seriesWorks, series, parsedWorkInfo, candidates)
                .GroupBy(w => w.Number)
                .OrderBy(g => g.Key)
                .Select(g => PickWork(seriesWorks, series, parsedWorkInfo, g))
                .ToList();

            if (works.Count == 1)
            {
                return works;
            }

            if (parsedWorkInfo.DailyPart is > 0 && parsedWorkInfo.DailyPart <= works.Count)
            {
                return new List<Work> { works[parsedWorkInfo.DailyPart.Value - 1] };
            }

            return new List<Work>();
        }

        private static bool IsChronologicalWork(Work work) => work.Kind is WorkKind.Chapter or WorkKind.Magazine;

        private List<Work> GetMonthWorks(SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo, List<Work> searchWorks)
        {
            var year = int.Parse(parsedWorkInfo.ReleaseDate[..4], CultureInfo.InvariantCulture);

            if (seriesWorks.Works.Any(w => Work.ParseIssueOfYear(w.NumberLabel) is { } issues && issues.Year == year && issues.Last > 12))
            {
                return new List<Work>();
            }

            return GetLabelWorks(seriesWorks, series, parsedWorkInfo, $"{int.Parse(parsedWorkInfo.ReleaseDate[5..], CultureInfo.InvariantCulture)}/{year}", searchWorks);
        }

        private List<Work> GetPreferredEdition(SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo, List<Work> candidates)
        {
            var releaseLanguages = parsedWorkInfo.Languages.Where(l => l != Language.Unknown).ToList();

            var inReleaseLanguage = candidates
                .Where(w => releaseLanguages.Any() && seriesWorks.GetCollections(w).Any(col => releaseLanguages.Contains(col.GetLanguage())))
                .ToList();

            var scoped = inReleaseLanguage.Any() ? inReleaseLanguage : candidates;

            var inSelectedCollection = scoped
                .Where(w => series.SelectedCollectionId.HasValue && seriesWorks.GetCollections(w).Any(col => col.Id == series.SelectedCollectionId.Value))
                .ToList();

            return inSelectedCollection.Any() ? inSelectedCollection : scoped;
        }

        private List<Work> GetOmnibus(SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo, List<Work> volumes)
        {
            if (volumes.Count < 2 || volumes.Count != parsedWorkInfo.VolumeNumbers.Count)
            {
                return null;
            }

            if (volumes.Any(v => seriesWorks.GetChildren(v).Empty()))
            {
                return null;
            }

            var chapterIds = volumes.SelectMany(seriesWorks.GetChildren).Select(w => w.Id).ToHashSet();

            var candidates = seriesWorks.Works
                .Where(w => w.Kind == WorkKind.Volume && !volumes.Contains(w))
                .Where(w => seriesWorks.GetChildren(w).Select(c => c.Id).ToHashSet().SetEquals(chapterIds))
                .ToList();
            var colored = candidates.Where(w => IsColoredEdition(seriesWorks, w)).ToList();

            if (parsedWorkInfo.ColoredEdition)
            {
                candidates = colored.Any() || volumes.Any(v => IsColoredEdition(seriesWorks, v)) ? colored : candidates;
            }
            else
            {
                candidates = candidates.Except(colored).ToList();
            }

            var omnibus = PickWork(seriesWorks, series, parsedWorkInfo, candidates);

            return omnibus == null ? null : new List<Work> { omnibus };
        }

        private List<Work> GetChapterWorks(SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo, List<decimal> numbers, List<Work> searchWorks, int volumeNumber)
        {
            var specialIds = parsedWorkInfo.NumberedSpecial ? GetSpecialVolumeChapterIds(seriesWorks) : null;
            var markedExtra = parsedWorkInfo.Special && !parsedWorkInfo.NumberedSpecial && !parsedWorkInfo.IsSplitChapter;
            var chapters = seriesWorks.Works.Where(w => (w.Kind is WorkKind.Chapter or WorkKind.Magazine || (w.Kind == WorkKind.PartialChapter && !markedExtra)) && w.EffectiveNumber.HasValue && (specialIds == null || w.VolumeNumber == 0 || specialIds.Contains(w.Id))).ToList();
            searchWorks = specialIds != null ? searchWorks?.Where(w => w.VolumeNumber == 0 || specialIds.Contains(w.Id)).ToList() : searchWorks;
            searchWorks = markedExtra ? searchWorks?.Where(w => w.Kind != WorkKind.PartialChapter).ToList() : searchWorks;
            var isRange = numbers.Count > 1 && numbers.All(n => n % 1 == 0) && numbers.Last() - numbers.First() == numbers.Count - 1;

            var candidates = isRange
                ? chapters.Where(w => numbers.Contains(w.EffectiveNumber.Value) || (w.CountType == WorkCountType.Main && w.Kind != WorkKind.PartialChapter && w.EffectiveNumber >= numbers.First() && w.EffectiveNumber <= numbers.Last()))
                : chapters.Where(w => numbers.Contains(w.EffectiveNumber.Value));

            var works = candidates
                .GroupBy(w => w.EffectiveNumber.Value)
                .OrderBy(g => g.Key)
                .Select(g => PickNumberedWork(seriesWorks, series, parsedWorkInfo, g.ToList(), FindInSearchCriteria(searchWorks, volumeNumber, g.Key)))
                .ToList();

            if (numbers.Count == 1 && parsedWorkInfo.IsDecimalSplit && parsedWorkInfo.SplitPartNumber is { } splitPart && splitPart is >= 1 and <= SplitChapterValidator.MaxSplitParts)
            {
                var decimalNumber = numbers[0] + (splitPart / 10m);
                var decimalWorks = chapters.Where(w => w.MatchesNumber(decimalNumber)).ToList();

                if (decimalWorks.Any())
                {
                    _logger.Debug("Chapter {0} part {1} is published as chapter {2}", numbers[0], splitPart, decimalNumber);

                    if (parsedWorkInfo.AbsoluteChapterNumbers.Contains(numbers[0]))
                    {
                        parsedWorkInfo.AbsoluteChapterNumbers = [decimalNumber];
                    }
                    else
                    {
                        parsedWorkInfo.ChapterNumbers = [decimalNumber];
                    }

                    parsedWorkInfo.IsSplitChapter = false;
                    parsedWorkInfo.IsDecimalSplit = false;
                    parsedWorkInfo.SplitPart = null;
                    parsedWorkInfo.SplitTotal = null;

                    return [PickNumberedWork(seriesWorks, series, parsedWorkInfo, decimalWorks, FindInSearchCriteria(searchWorks, volumeNumber, decimalNumber))];
                }
            }

            return works;
        }

        private Work PickNumberedWork(SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo, List<Work> works, Work searched)
        {
            var candidates = !parsedWorkInfo.NumberedSpecial && works.Any(w => w.CountType == WorkCountType.Extra) ? works.Where(w => w.Kind != WorkKind.PartialChapter).ToList() : works;

            return PickSearchedWork(seriesWorks, series, parsedWorkInfo, candidates, candidates.Any(w => w.Id == searched?.Id) ? searched : null);
        }

        private static Work FindInSearchCriteria(List<Work> searchWorks, int volumeNumber, decimal number)
        {
            var searched = searchWorks?.Where(w => w.Kind is WorkKind.Chapter or WorkKind.PartialChapter or WorkKind.Magazine && w.MatchesNumber(number) && (volumeNumber is not > 0 || w.VolumeNumber == volumeNumber)).ToList();

            return searched?.Count == 1 ? searched[0] : null;
        }

        private Work PickSearchedWork(SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo, List<Work> candidates, Work searched)
        {
            if (searched == null)
            {
                return PickWork(seriesWorks, series, parsedWorkInfo, candidates);
            }

            var named = GetNamedSeriesWorkIds(series, parsedWorkInfo, candidates);

            return named.Any() && !named.Contains(searched.Id) ? PickWork(seriesWorks, series, parsedWorkInfo, candidates, named) : searched;
        }

        private Work PickWork(SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo, IEnumerable<Work> candidates, HashSet<int> named = null)
        {
            var releaseLanguages = parsedWorkInfo.Languages.Where(l => l != Language.Unknown).ToList();
            var list = candidates.ToList();
            named ??= GetNamedSeriesWorkIds(series, parsedWorkInfo, list);

            return list
                .Select(w => new { Work = w, Collections = seriesWorks.GetCollections(w) })
                .OrderBy(c => named.Contains(c.Work.Id) ? 0 : 1)
                .ThenBy(c => releaseLanguages.Any() && c.Collections.Any(col => releaseLanguages.Contains(col.GetLanguage())) ? 0 : 1)
                .ThenBy(c => series.SelectedCollectionId.HasValue && c.Collections.Any(col => col.Id == series.SelectedCollectionId.Value) ? 0 : 1)
                .ThenBy(c => parsedWorkInfo.VolumeNumbers.FirstOrDefault() > 0 && c.Work.VolumeNumber == parsedWorkInfo.VolumeNumbers.First() ? 0 : 1)
                .ThenByDescending(c => c.Collections.Select(col => seriesWorks.Members.Count(m => m.CollectionId == col.Id)).DefaultIfEmpty(0).Max())
                .ThenBy(c => c.Work.Id)
                .Select(c => c.Work)
                .FirstOrDefault();
        }

        private sealed record NamedSeries(Series Series);

        private HashSet<int> GetNamedSeriesWorkIds(Series series, ParsedWorkInfo parsedWorkInfo, List<Work> candidates)
        {
            if (series.SeriesType != SeriesType.Magazine || candidates.Count < 2 || parsedWorkInfo.SeriesTitle.IsNullOrWhiteSpace())
            {
                return new HashSet<int>();
            }

            var named = _namedSeries.GetValue(parsedWorkInfo, info => new NamedSeries(FindNamedSeries(series, info))).Series;

            if (named == null || named.Id == series.Id)
            {
                return new HashSet<int>();
            }

            return _workService.GetWorkLinks(candidates.Select(w => w.Id).ToList())
                               .Where(l => l.SeriesId == named.Id)
                               .Select(l => l.WorkId)
                               .ToHashSet();
        }

        private static string WithoutSeriesTitle(Series series, string title)
        {
            if (title.IsNullOrWhiteSpace())
            {
                return title;
            }

            for (var index = title.IndexOf(" - ", StringComparison.Ordinal); index > 0; index = title.IndexOf(" - ", index + 3, StringComparison.Ordinal))
            {
                if (title.Substring(0, index).CleanSeriesTitle() == series.CleanTitle)
                {
                    return title.Substring(index + 3);
                }
            }

            return title;
        }

        private Series FindNamedSeries(Series series, ParsedWorkInfo parsedWorkInfo)
        {
            var title = WithoutSeriesTitle(series, parsedWorkInfo.SeriesTitle);
            var titleInfo = parsedWorkInfo.SeriesTitleInfo;
            var named = new ParsedWorkInfo
            {
                SeriesTitle = title,
                SeriesTitleInfo = new SeriesTitleInfo
                {
                    Title = titleInfo == null ? title : WithoutSeriesTitle(series, titleInfo.Title),
                    TitleWithoutYear = titleInfo == null ? title : WithoutSeriesTitle(series, titleInfo.TitleWithoutYear),
                    Year = titleInfo?.Year ?? 0,
                    AllTitles = titleInfo?.AllTitles?.Select(t => WithoutSeriesTitle(series, t)).ToArray()
                }
            };

            return FindSeriesByTitles(named, null);
        }

        public Series GetSeries(string title)
        {
            return GetSeriesMatch(title).Series;
        }

        public FindSeriesResult GetSeriesMatch(string title)
        {
            var ambiguousSeries = new List<Series>();
            var result = FindSeriesByTitle(title, ambiguousSeries);

            if (result.Series == null && ambiguousSeries.Any())
            {
                _logger.Debug("Title {0} matches multiple series: {1}", title, string.Join(", ", ambiguousSeries));
                result.AmbiguousSeries = ambiguousSeries;
            }

            return result;
        }

        private FindSeriesResult FindSeriesByTitle(string title, List<Series> ambiguousSeries)
        {
            var parsedWorkInfo = Parser.ParseTitle(title);

            if (parsedWorkInfo == null)
            {
                return CreateResult(SelectTitleMatch(_seriesService.FindAllByTitle(title), ambiguousSeries), SeriesMatchType.Title);
            }

            return CreateResult(FindSeriesByTitles(parsedWorkInfo, ambiguousSeries) ?? SelectByCoverYear(parsedWorkInfo, ambiguousSeries), SeriesMatchType.Title);
        }

        private Series SelectByCoverYear(ParsedWorkInfo parsedWorkInfo, List<Series> ambiguousSeries)
        {
            var candidates = ambiguousSeries?.Where(s => CoverYearMatcher.Applies(parsedWorkInfo, s)).ToList() ?? new List<Series>();

            if (candidates.Count < 2 || candidates.Count != ambiguousSeries.Count)
            {
                return null;
            }

            var coverYear = parsedWorkInfo.CoverYear.Value;
            var fitting = candidates.Where(s => CoverYearMatcher.FitsSeries(coverYear, s) || CoverYearMatcher.ReleaseYears(GetParsedWorks(s, parsedWorkInfo)).Any(y => CoverYearMatcher.FitsReleaseYear(coverYear, y))).ToList();

            if (fitting.Count != 1)
            {
                return null;
            }

            _logger.Debug("Selected {0} for {1} by cover year {2}", fitting[0], parsedWorkInfo.SeriesTitle, coverYear);

            return fitting[0];
        }

        private IEnumerable<Work> GetParsedWorks(Series series, ParsedWorkInfo parsedWorkInfo)
        {
            var works = _workService.GetSeriesWorks(series.Id).Works.Where(w => w.Kind != WorkKind.Volume);

            return parsedWorkInfo.IssueLabel.IsNotNullOrWhiteSpace()
                ? works.Where(w => w.MatchesLabel(parsedWorkInfo.IssueLabel))
                : works.Where(w => parsedWorkInfo.AbsoluteChapterNumbers.Any(w.MatchesNumber));
        }

        private Series FindSeriesByTitles(ParsedWorkInfo parsedWorkInfo, List<Series> ambiguousSeries)
        {
            var series = FindByAlternativeTitle(parsedWorkInfo.SeriesTitle) ?? SelectTitleMatch(_seriesService.FindAllByTitle(parsedWorkInfo.SeriesTitle), ambiguousSeries);

            if (series == null && parsedWorkInfo.SeriesTitleInfo.AllTitles != null)
            {
                series = GetSeriesByAllTitles(parsedWorkInfo, ambiguousSeries);
            }

            if (series == null)
            {
                series = SelectTitleMatch(_seriesService.FindAllByTitle(parsedWorkInfo.SeriesTitleInfo.TitleWithoutYear, parsedWorkInfo.SeriesTitleInfo.Year), ambiguousSeries);
            }

            return series;
        }

        private static FindSeriesResult CreateResult(Series series, SeriesMatchType matchType)
        {
            return new FindSeriesResult(series, series == null ? SeriesMatchType.Unknown : matchType);
        }

        private Series GetSeriesByAllTitles(ParsedWorkInfo parsedWorkInfo, List<Series> ambiguousSeries)
        {
            var year = parsedWorkInfo.SeriesTitleInfo.Year;
            Series foundSeries = null;
            Guid? foundForeignSeriesId = null;

            // Match each title individually, they must all resolve to the same gutterid
            foreach (var title in parsedWorkInfo.SeriesTitleInfo.AllTitles)
            {
                Series series = null;

                if (year > 0)
                {
                    series = SelectTitleMatch(_seriesService.FindAllByTitle(title, year), ambiguousSeries);

                    // Fall back to title + year being part of the title, this will allow
                    // matching series with the same name that include the year in the title.
                    if (series == null)
                    {
                        series = SelectTitleMatch(_seriesService.FindAllByTitle($"{title} {year}"), ambiguousSeries);
                    }
                }
                else
                {
                    series = SelectTitleMatch(_seriesService.FindAllByTitle(title), ambiguousSeries);
                }

                series ??= FindByAlternativeTitle(title);

                var foreignSeriesId = series?.ForeignSeriesId;

                if (!foreignSeriesId.HasValue)
                {
                    _logger.Trace("Title {0} not matching any series.", title);
                    continue;
                }

                if (foundForeignSeriesId.HasValue && foreignSeriesId != foundForeignSeriesId)
                {
                    _logger.Trace("Title {0} both matches gutterid {1} and {2}, no series selected.", parsedWorkInfo.SeriesTitle, foundForeignSeriesId, foreignSeriesId);
                    return null;
                }

                if (foundSeries == null)
                {
                    foundSeries = series;
                }

                foundForeignSeriesId = foreignSeriesId;
            }

            if (foundSeries == null && foundForeignSeriesId.HasValue)
            {
                foundSeries = _seriesService.FindByForeignSeriesId(foundForeignSeriesId.Value);
            }

            return foundSeries;
        }

        private Series GetSeriesAliasTitleAndYear(ParsedWorkInfo parsedWorkInfo)
        {
            var year = parsedWorkInfo.SeriesTitleInfo.Year;
            var titleWithoutyear = parsedWorkInfo.SeriesTitleInfo.TitleWithoutYear;
            var series = FindByAlternativeTitle(titleWithoutyear);

            return series != null && series.Year == year ? series : null;
        }

        private Series FindByAlternativeTitle(string title)
        {
            if (title.IsNullOrWhiteSpace())
            {
                return null;
            }

            var seriesIds = _alternativeTitleService.FindSeriesIdsByCleanTitles(new List<string> { title.CleanSeriesTitle() });

            if (seriesIds.Count != 1)
            {
                return null;
            }

            var titleMatches = _seriesService.FindAllByTitle(title);

            if (titleMatches.Count > 1 || (titleMatches.Count == 1 && titleMatches[0].Id != seriesIds.First()))
            {
                return null;
            }

            return titleMatches.FirstOrDefault() ?? _seriesService.GetSeries(seriesIds.First());
        }

        public RemoteWork Map(ParsedWorkInfo parsedWorkInfo, Guid foreignSeriesId, SearchCriteriaBase searchCriteria = null, Dictionary<string, string> externalIds = null)
        {
            return Map(parsedWorkInfo, foreignSeriesId, null, searchCriteria, externalIds);
        }

        public RemoteWork Map(ParsedWorkInfo parsedWorkInfo, Series series)
        {
            return Map(parsedWorkInfo, Guid.Empty, series, null);
        }

        public RemoteWork Map(ParsedWorkInfo parsedWorkInfo, int seriesId, IEnumerable<int> workIds)
        {
            return new RemoteWork
                   {
                       ParsedWorkInfo = parsedWorkInfo,
                       Series = _seriesService.GetSeries(seriesId),
                       SeriesWorks = _workService.GetSeriesWorks(seriesId),
                       Works = _workService.GetWorks(seriesId, workIds)
                   };
        }

        private RemoteWork Map(ParsedWorkInfo parsedWorkInfo, Guid foreignSeriesId, Series series, SearchCriteriaBase searchCriteria, Dictionary<string, string> externalIds = null)
        {
            var remoteWork = new RemoteWork
            {
                ParsedWorkInfo = parsedWorkInfo
            };

            if (series == null)
            {
                var seriesMatch = FindSeries(parsedWorkInfo, foreignSeriesId, searchCriteria, externalIds);

                if (seriesMatch != null)
                {
                    series = seriesMatch.Series;
                    remoteWork.SeriesMatchType = seriesMatch.MatchType;
                    remoteWork.AmbiguousSeries = seriesMatch.AmbiguousSeries;
                }
            }

            if (series != null)
            {
                remoteWork.Series = series;
                remoteWork.SeriesWorks = searchCriteria?.SeriesWorks != null && searchCriteria.Series?.Id == series.Id
                    ? searchCriteria.SeriesWorks
                    : _workService.GetSeriesWorks(series.Id);

                if (ValidateParsedWorkInfo.ValidateForSeriesType(parsedWorkInfo, series))
                {
                    remoteWork.Works = GetWorks(parsedWorkInfo, series, remoteWork.SeriesWorks, searchCriteria?.Series?.Id == series.Id ? searchCriteria.Works : null);
                }
            }

            remoteWork.Languages = parsedWorkInfo.Languages;

            if (searchCriteria != null)
            {
                var requestedWorks = searchCriteria.Works.Select(w => w.Id).ToHashSet();
                remoteWork.ChapterRequested = remoteWork.Works.Any(w => requestedWorks.Contains(w.Id));

                if (!remoteWork.ChapterRequested && remoteWork.Series != null && remoteWork.Works.Any())
                {
                    var seriesWorks = remoteWork.SeriesWorks;
                    remoteWork.ChapterRequested = seriesWorks.GetCoveredIds(remoteWork.Works).Overlaps(seriesWorks.GetCoveredIds(searchCriteria.Works));
                }
            }

            return remoteWork;
        }

        public ParsedWorkInfo ParseSpecialChapterTitle(ParsedWorkInfo parsedWorkInfo, string releaseTitle, Guid foreignSeriesId, SearchCriteriaBase searchCriteria = null, Dictionary<string, string> externalIds = null)
        {
            if (searchCriteria != null)
            {
                if (foreignSeriesId != Guid.Empty && foreignSeriesId == searchCriteria.Series.ForeignSeriesId)
                {
                    return ParseSpecialChapterTitle(parsedWorkInfo, releaseTitle, searchCriteria.Series);
                }

                if (externalIds != null)
                {
                    foreach (var (name, id) in externalIds)
                    {
                        var link = _seriesExternalLinkService.FindBySeriesIdAndName(searchCriteria.Series.Id, name);

                        if (link != null && link.ExternalId == id)
                        {
                            return ParseSpecialChapterTitle(parsedWorkInfo, releaseTitle, searchCriteria.Series);
                        }
                    }
                }
            }

            var series = GetSeries(releaseTitle);

            if (series == null)
            {
                series = _seriesService.FindByTitleInexact(releaseTitle);
            }

            if (series == null && foreignSeriesId != Guid.Empty)
            {
                series = _seriesService.FindByForeignSeriesId(foreignSeriesId);
            }

            if (series == null && externalIds != null)
            {
                foreach (var (name, id) in externalIds)
                {
                    var externalLink = _seriesExternalLinkService.FindByExternalId(name, id);

                    if (externalLink != null)
                    {
                        series = _seriesService.GetSeries(externalLink.SeriesId);

                        if (series != null)
                        {
                            break;
                        }
                    }
                }
            }

            if (series == null)
            {
                _logger.Debug("No matching series {0}", releaseTitle);
                return null;
            }

            return ParseSpecialChapterTitle(parsedWorkInfo, releaseTitle, series);
        }

        public ParsedWorkInfo ParseSpecialChapterTitle(ParsedWorkInfo parsedWorkInfo, string releaseTitle, Series series)
        {
            if (parsedWorkInfo is { Special: true, NumberedSpecial: false } && Parser.IsMarkedDecimal(releaseTitle) && GetWorks(parsedWorkInfo, series).Any())
            {
                return null;
            }

            var work = _workService.FindWorkByTitle(series.Id, releaseTitle);

            if (work == null)
            {
                return null;
            }

            var info = new ParsedWorkInfo
            {
                ReleaseTitle = releaseTitle,
                SeriesTitle = series.Title,
                SeriesTitleInfo = new SeriesTitleInfo
                    {
                        Title = series.Title
                    },
                FullVolume = work.Kind == WorkKind.Volume,
                Quality = QualityParser.ParseQuality(releaseTitle),
                ReleaseGroup = ReleaseGroupParser.ParseReleaseGroup(releaseTitle),
                Languages = LanguageParser.ParseLanguages(releaseTitle),
                ColoredEdition = Parser.IsColoredEdition(releaseTitle),
                TranslationType = TranslationParser.ParseTranslationType(releaseTitle),
                Upscaled = UpscaleParser.IsUpscaled(releaseTitle),
                Webtoon = WebtoonParser.IsWebtoon(releaseTitle),
                CoverToCover = CoverToCoverParser.IsCoverToCover(releaseTitle),
                Edited = EditedParser.IsEdited(releaseTitle),
                CollectedEdition = Parser.CollectedEditionRegex().IsMatch(releaseTitle),
                Special = true
            };

            if (!work.HasNumber)
            {
                info.WorkId = work.Id;

                if (parsedWorkInfo != null)
                {
                    info.IsSplitChapter = parsedWorkInfo.IsSplitChapter;
                    info.IsDecimalSplit = parsedWorkInfo.IsDecimalSplit;
                    info.SplitPart = parsedWorkInfo.SplitPart;
                    info.SplitTotal = parsedWorkInfo.SplitTotal;
                }
            }
            else if (work.EffectiveNumber == null)
            {
                info.VolumeNumbers = work.VolumeNumber.HasValue ? [work.VolumeNumber.Value] : [];
                info.IssueLabel = work.NumberLabel;
            }
            else if (work.Kind == WorkKind.Volume && work.NumberLabel.IsNotNullOrWhiteSpace() && work.EffectiveNumber % 1 != 0)
            {
                info.IssueLabel = work.NumberLabel;
            }
            else if (work.Kind == WorkKind.Volume)
            {
                info.VolumeNumbers = [(int)work.EffectiveNumber.Value];
            }
            else
            {
                info.VolumeNumbers = work.VolumeNumber.HasValue ? [work.VolumeNumber.Value] : [];
                info.ChapterNumbers = [work.EffectiveNumber.Value];
            }

            _logger.Debug("Found special work {0} for title '{1}'", info, releaseTitle);

            return info;
        }

        private FindSeriesResult FindSeries(ParsedWorkInfo parsedWorkInfo, Guid foreignSeriesId, SearchCriteriaBase searchCriteria, Dictionary<string, string> externalIds = null)
        {
            var series = FindByAlternativeTitle(parsedWorkInfo.SeriesTitle);

            if (series != null)
            {
                return new FindSeriesResult(searchCriteria?.Series.Id == series.Id ? searchCriteria.Series : series, SeriesMatchType.Alias);
            }

            if (searchCriteria != null)
            {
                if (searchCriteria.Series.CleanOriginalTitle.IsNotNullOrWhiteSpace() &&
                    searchCriteria.Series.CleanOriginalTitle == parsedWorkInfo.SeriesTitle.CleanSeriesTitle())
                {
                    return new FindSeriesResult(searchCriteria.Series, SeriesMatchType.Title);
                }

                if (searchCriteria.Series.CleanTitle == parsedWorkInfo.SeriesTitle.CleanSeriesTitle())
                {
                    return new FindSeriesResult(searchCriteria.Series, SeriesMatchType.Title);
                }

                if (foreignSeriesId != Guid.Empty && foreignSeriesId == searchCriteria.Series.ForeignSeriesId)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching series by Gutter ID {0}, an alias may be needed for: {1}", foreignSeriesId, parsedWorkInfo.SeriesTitle)
                           .Property("ForeignSeriesId", foreignSeriesId)
                           .Property("ParsedWorkInfo", parsedWorkInfo)
                           .WriteSentryWarn("ForeignSeriesIdMatch", foreignSeriesId.ToString(), parsedWorkInfo.SeriesTitle)
                           .Log();

                    return new FindSeriesResult(searchCriteria.Series, SeriesMatchType.Id);
                }

                if (externalIds != null)
                {
                    foreach (var (name, id) in externalIds)
                    {
                        var link = _seriesExternalLinkService.FindBySeriesIdAndName(searchCriteria.Series.Id, name);

                        if (link != null && link.ExternalId == id)
                        {
                            _logger.ForDebugEvent()
                                   .Message("Found matching series by {0} ID {1}, an alias may be needed for: {2}", name, id, parsedWorkInfo.SeriesTitle)
                                   .Property("ExternalId", id)
                                   .Property("ParsedWorkInfo", parsedWorkInfo)
                                   .Log();

                            return new FindSeriesResult(searchCriteria.Series, SeriesMatchType.Id);
                        }
                    }
                }
            }

            var ambiguousSeries = new List<Series>();
            var matchType = SeriesMatchType.Unknown;
            series = SelectTitleMatch(_seriesService.FindAllByTitle(parsedWorkInfo.SeriesTitle), ambiguousSeries);

            if (series != null)
            {
                matchType = SeriesMatchType.Title;
            }

            if (series == null && parsedWorkInfo.SeriesTitleInfo.AllTitles != null)
            {
                series = GetSeriesByAllTitles(parsedWorkInfo, ambiguousSeries);
                matchType = SeriesMatchType.Title;
            }

            if (series == null && parsedWorkInfo.SeriesTitleInfo.Year > 0)
            {
                series = SelectTitleMatch(_seriesService.FindAllByTitle(parsedWorkInfo.SeriesTitleInfo.TitleWithoutYear, parsedWorkInfo.SeriesTitleInfo.Year), ambiguousSeries);
                matchType = SeriesMatchType.Title;

                if (series == null)
                {
                    series = GetSeriesAliasTitleAndYear(parsedWorkInfo);
                    matchType = SeriesMatchType.Alias;
                }
            }

            if (series == null && foreignSeriesId != Guid.Empty)
            {
                series = _seriesService.FindByForeignSeriesId(foreignSeriesId);

                if (series != null)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching series by Gutter ID {0}, an alias may be needed for: {1}", foreignSeriesId, parsedWorkInfo.SeriesTitle)
                           .Property("ForeignSeriesId", foreignSeriesId)
                           .Property("ParsedWorkInfo", parsedWorkInfo)
                           .WriteSentryWarn("ForeignSeriesIdMatch", foreignSeriesId.ToString(), parsedWorkInfo.SeriesTitle)
                           .Log();

                    matchType = SeriesMatchType.Id;
                }
            }

            if (series == null && externalIds != null)
            {
                foreach (var (name, id) in externalIds)
                {
                    var externalLink = _seriesExternalLinkService.FindByExternalId(name, id);

                    if (externalLink != null)
                    {
                        var linkedSeries = _seriesService.GetSeries(externalLink.SeriesId);

                        if (linkedSeries != null)
                        {
                            series = linkedSeries;
                            _logger.ForDebugEvent()
                                   .Message("Found matching series by {0} ID {1}, an alias may be needed for: {2}", name, id, parsedWorkInfo.SeriesTitle)
                                   .Property("ExternalId", id)
                                   .Property("ParsedWorkInfo", parsedWorkInfo)
                                   .Log();
                            matchType = SeriesMatchType.Id;
                            break;
                        }
                    }
                }
            }

            if (series == null && ambiguousSeries.Any())
            {
                series = SelectByCoverYear(parsedWorkInfo, ambiguousSeries);

                if (series != null)
                {
                    return new FindSeriesResult(series, SeriesMatchType.Title);
                }

                _logger.Debug("Unable to select a series for {0}, matches multiple series: {1}", parsedWorkInfo.SeriesTitle, string.Join(", ", ambiguousSeries));
                return new FindSeriesResult(null, SeriesMatchType.Unknown) { AmbiguousSeries = ambiguousSeries };
            }

            if (series == null)
            {
                _logger.Debug("No matching series {0}", parsedWorkInfo.SeriesTitle);
                return null;
            }

            return new FindSeriesResult(series, matchType);
        }

        private static Series SelectTitleMatch(List<Series> titleMatches, List<Series> ambiguousSeries)
        {
            if (titleMatches.Count == 1)
            {
                return titleMatches.First();
            }

            AddAmbiguousSeries(titleMatches, ambiguousSeries);

            return null;
        }

        private static void AddAmbiguousSeries(List<Series> matches, List<Series> ambiguousSeries)
        {
            ambiguousSeries?.AddRange(matches.Where(s => ambiguousSeries.All(a => a.Id != s.Id)));
        }
    }
}
