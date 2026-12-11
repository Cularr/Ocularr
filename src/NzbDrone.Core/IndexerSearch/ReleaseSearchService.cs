using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.IndexerSearch
{
    public interface ISearchForReleases
    {
        Task<List<DownloadDecision>> WorkSearch(int workId, bool userInvokedSearch, bool interactiveSearch);
        Task<List<DownloadDecision>> WorkSearch(Work work, bool userInvokedSearch, bool interactiveSearch);
        Task<List<DownloadDecision>> WorkSearch(Work work, bool userInvokedSearch, bool interactiveSearch, TitleSearchResult titleSearch);
        Task<TitleSearchResult> TitleSearch(Series series, List<Work> works, bool userInvokedSearch);
        Task<List<DownloadDecision>> VolumeSearch(Work volume, bool missingOnly, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch);
        Task<List<DownloadDecision>> VolumeSearch(Work volume, List<Work> works, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch);
        Task<List<DownloadDecision>> YearSearch(int seriesId, int year, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch);
    }

    public class ReleaseSearchService : ISearchForReleases
    {
        private readonly IIndexerFactory _indexerFactory;
        private readonly IAlternativeTitleService _alternativeTitleService;
        private readonly IQualityProfileService _qualityProfileService;
        private readonly ISeriesService _seriesService;
        private readonly IWorkService _workService;
        private readonly IMakeDownloadDecision _makeDownloadDecision;
        private readonly Logger _logger;

        public ReleaseSearchService(IIndexerFactory indexerFactory,
                                IAlternativeTitleService alternativeTitleService,
                                IQualityProfileService qualityProfileService,
                                ISeriesService seriesService,
                                IWorkService workService,
                                IMakeDownloadDecision makeDownloadDecision,
                                Logger logger)
        {
            _indexerFactory = indexerFactory;
            _alternativeTitleService = alternativeTitleService;
            _qualityProfileService = qualityProfileService;
            _seriesService = seriesService;
            _workService = workService;
            _makeDownloadDecision = makeDownloadDecision;
            _logger = logger;
        }

        public async Task<List<DownloadDecision>> WorkSearch(int workId, bool userInvokedSearch, bool interactiveSearch)
        {
            var work = _workService.GetWork(workId);

            return await WorkSearch(work, userInvokedSearch, interactiveSearch);
        }

        public async Task<List<DownloadDecision>> WorkSearch(Work work, bool userInvokedSearch, bool interactiveSearch)
        {
            var series = _seriesService.GetSeries(work.SeriesId);
            var seriesWorks = _workService.GetSeriesWorks(series.Id);

            if (work.Kind == WorkKind.Volume)
            {
                return await SearchVolume(series, seriesWorks, work, seriesWorks.GetChildren(work).Prepend(work).ToList(), false, userInvokedSearch, interactiveSearch);
            }

            return await SearchChapter(series, seriesWorks, work, false, userInvokedSearch, interactiveSearch);
        }

        public async Task<List<DownloadDecision>> WorkSearch(Work work, bool userInvokedSearch, bool interactiveSearch, TitleSearchResult titleSearch)
        {
            var series = _seriesService.GetSeries(work.SeriesId);
            var seriesWorks = _workService.GetSeriesWorks(series.Id);

            return await SearchChapter(series, seriesWorks, work, false, userInvokedSearch, interactiveSearch, titleSearch);
        }

        public async Task<TitleSearchResult> TitleSearch(Series series, List<Work> works, bool userInvokedSearch)
        {
            return await SearchTitle(series, _workService.GetSeriesWorks(series.Id), works, false, userInvokedSearch);
        }

        public async Task<List<DownloadDecision>> VolumeSearch(Work volume, bool missingOnly, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var series = _seriesService.GetSeries(volume.SeriesId);
            var seriesWorks = _workService.GetSeriesWorks(series.Id);
            var works = seriesWorks.GetChildren(volume).Prepend(volume).ToList();

            if (missingOnly)
            {
                works = works.Where(w => !w.HasFile).ToList();
            }

            if (works.Count == 0)
            {
                _logger.Debug("No wanted chapters found for volume {0}", volume);
                return new List<DownloadDecision>();
            }

            return await SearchVolume(series, seriesWorks, volume, works, monitoredOnly, userInvokedSearch, interactiveSearch);
        }

        public async Task<List<DownloadDecision>> VolumeSearch(Work volume, List<Work> works, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var series = _seriesService.GetSeries(volume.SeriesId);
            var seriesWorks = _workService.GetSeriesWorks(series.Id);

            return await SearchVolume(series, seriesWorks, volume, works, monitoredOnly, userInvokedSearch, interactiveSearch);
        }

        public async Task<List<DownloadDecision>> YearSearch(int seriesId, int year, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var series = _seriesService.GetSeries(seriesId);
            var works = _workService.GetYearWorks(seriesId, year);

            if (works.Count == 0)
            {
                _logger.Debug("No magazine works found for {0} in {1}", series, year);
                return new List<DownloadDecision>();
            }

            return await SearchChronologicalVolume(series, works, monitoredOnly, userInvokedSearch, interactiveSearch);
        }

        private async Task<List<DownloadDecision>> SearchChapter(Series series, SeriesWorks seriesWorks, Work chapter, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch, TitleSearchResult titleSearch = null)
        {
            if (series.Ordering == Order.Chronological && chapter.Kind != WorkKind.PartialChapter && chapter.ReleaseDate.IsNotNullOrWhiteSpace() && !chapter.HasPartialReleaseDate)
            {
                return await SearchChronological(series, chapter, monitoredOnly, userInvokedSearch, interactiveSearch);
            }

            if (!chapter.HasNumber)
            {
                return await SearchSeriesTitle(series, seriesWorks, new List<Work> { chapter }, monitoredOnly, userInvokedSearch, interactiveSearch, titleSearch);
            }

            if (series.Ordering == Order.Sequential)
            {
                if (chapter.CountType == WorkCountType.Extra && chapter.AbsoluteNumber == null)
                {
                    return await SearchSpecial(series, seriesWorks, new List<Work> { chapter }, monitoredOnly, userInvokedSearch, interactiveSearch, titleSearch);
                }

                return await SearchSequential(series, seriesWorks, chapter, monitoredOnly, userInvokedSearch, interactiveSearch, false, titleSearch);
            }

            if (chapter.CountType == WorkCountType.Extra)
            {
                return await SearchSpecial(series, seriesWorks, new List<Work> { chapter }, monitoredOnly, userInvokedSearch, interactiveSearch, titleSearch);
            }

            return await SearchSingle(series, seriesWorks, chapter, monitoredOnly, userInvokedSearch, interactiveSearch, titleSearch);
        }

        private static bool HasNonNumericLabel(Work work)
        {
            return work.NumberLabel.IsNotNullOrWhiteSpace() && work.EffectiveNumber == null;
        }

        private async Task<List<DownloadDecision>> SearchVolume(Series series, SeriesWorks seriesWorks, Work volume, List<Work> works, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            if (!volume.HasNumber && series.Ordering != Order.Sequential && !(series.Ordering == Order.Chronological && works.Any(w => w.Kind != WorkKind.Volume && w.HasExactReleaseDate)))
            {
                return await SearchSeriesTitle(series, seriesWorks, works, monitoredOnly, userInvokedSearch, interactiveSearch);
            }

            if (HasNonNumericLabel(volume) || (volume.NumberLabel.IsNotNullOrWhiteSpace() && volume.EffectiveNumber % 1 != 0))
            {
                if (series.Ordering == Order.Hierarchical)
                {
                    return await SearchSpecial(series, seriesWorks, works, monitoredOnly, userInvokedSearch, interactiveSearch);
                }

                var specialDecisions = await SearchSpecial(series, seriesWorks, new List<Work> { volume }, monitoredOnly, userInvokedSearch, interactiveSearch);

                var chaptersToSearch = works
                    .Where(w => w.Kind != WorkKind.Volume)
                    .Where(ep => interactiveSearch || !monitoredOnly || ep.Monitored)
                    .Where(ep => !ep.ReleaseDateUtc.HasValue || ep.ReleaseDateUtc.Value.Before(DateTime.UtcNow));

                foreach (var chapter in chaptersToSearch)
                {
                    specialDecisions.AddRange(await SearchChapter(series, seriesWorks, chapter, monitoredOnly, userInvokedSearch, interactiveSearch));
                }

                return DeDupeDecisions(specialDecisions);
            }

            if (series.Ordering == Order.Sequential)
            {
                return await SearchSequentialVolume(series, seriesWorks, volume, works, monitoredOnly, userInvokedSearch, interactiveSearch);
            }

            if (series.Ordering == Order.Chronological)
            {
                return await SearchChronologicalVolume(series, works, monitoredOnly, userInvokedSearch, interactiveSearch);
            }

            var searchSpec = Get<VolumeSearchCriteria>(series, seriesWorks, works, monitoredOnly, userInvokedSearch, interactiveSearch);
            searchSpec.VolumeNumber = (int)(volume.EffectiveNumber ?? 0);

            var decisions = await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec);

            return DeDupeDecisions(decisions);
        }

        private async Task<List<DownloadDecision>> SearchSingle(Series series, SeriesWorks seriesWorks, Work chapter, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch, TitleSearchResult titleSearch = null)
        {
            if (HasNonNumericLabel(chapter))
            {
                return await SearchSpecial(series, seriesWorks, new List<Work> { chapter }, monitoredOnly, userInvokedSearch, interactiveSearch, titleSearch);
            }

            var searchSpec = Get<SingleChapterSearchCriteria>(series, seriesWorks, new List<Work> { chapter }, monitoredOnly, userInvokedSearch, interactiveSearch);
            searchSpec.ChapterNumber = chapter.EffectiveNumber ?? 0;
            searchSpec.VolumeNumber = (int)(seriesWorks.GetVolumeNumber(chapter, series.SelectedCollectionId) ?? 0);

            var decisions = await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec, titleSearch);

            return DeDupeDecisions(decisions);
        }

        private async Task<List<DownloadDecision>> SearchChronological(Series series, Work chapter, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var releaseDate = DateTime.ParseExact(chapter.ReleaseDate, Work.RELEASE_DATE_FORMAT, CultureInfo.InvariantCulture);
            var searchSpec = Get<ChronologicalChapterSearchCriteria>(series, null, new List<Work> { chapter }, monitoredOnly, userInvokedSearch, interactiveSearch);
            searchSpec.ReleaseDate = releaseDate;

            var downloadDecisions = await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec);

            return DeDupeDecisions(downloadDecisions);
        }

        private async Task<List<DownloadDecision>> SearchSequential(Series series, SeriesWorks seriesWorks, Work chapter, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch, bool isVolumeSearch = false, TitleSearchResult titleSearch = null)
        {
            if (HasNonNumericLabel(chapter))
            {
                return await SearchSpecial(series, seriesWorks, new List<Work> { chapter }, monitoredOnly, userInvokedSearch, interactiveSearch, titleSearch);
            }

            var searchSpec = Get<SequentialChapterSearchCriteria>(series, seriesWorks, new List<Work> { chapter }, monitoredOnly, userInvokedSearch, interactiveSearch);

            searchSpec.IsVolumeSearch = isVolumeSearch;
            searchSpec.VolumeNumber = (int)(seriesWorks.GetVolumeNumber(chapter, series.SelectedCollectionId) ?? 0);
            searchSpec.ChapterNumber = chapter.EffectiveNumber ?? 0;
            searchSpec.AbsoluteChapterNumber = chapter.AbsoluteNumber ?? 0;

            var downloadDecisions = await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec, titleSearch);

            return DeDupeDecisions(downloadDecisions);
        }

        private async Task<List<DownloadDecision>> SearchSpecial(Series series, SeriesWorks seriesWorks, List<Work> chapters, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch, TitleSearchResult titleSearch = null)
        {
            var downloadDecisions = new List<DownloadDecision>();

            var searchSpec = Get<SpecialChapterSearchCriteria>(series, seriesWorks, chapters, monitoredOnly, userInvokedSearch, interactiveSearch);

            searchSpec.ChapterQueryTitles = chapters.Where(e => !string.IsNullOrWhiteSpace(e.Title))
                                                    .Where(e => interactiveSearch || !monitoredOnly || e.Monitored)
                                                    .SelectMany(e => searchSpec.SceneTitleLanguages.SelectMany(t => new[] { e.Title, e.TitleIn(t.Language) }.Where(w => w.IsNotNullOrWhiteSpace()).Select(w => SearchCriteriaBase.GetCleanSceneTitle(t.Title) + " " + SearchCriteriaBase.GetCleanSceneTitle(w))))
                                                    .Distinct(StringComparer.InvariantCultureIgnoreCase)
                                                    .ToArray();

            downloadDecisions.AddRange(await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec));

            foreach (var chapter in chapters.Where(e => e.EffectiveNumber.HasValue))
            {
                if (!interactiveSearch && monitoredOnly && !chapter.Monitored)
                {
                    continue;
                }

                downloadDecisions.AddRange(await SearchSingle(series, seriesWorks, chapter, monitoredOnly, userInvokedSearch, interactiveSearch, titleSearch));
            }

            return DeDupeDecisions(downloadDecisions);
        }

        private async Task<List<DownloadDecision>> SearchSeriesTitle(Series series, SeriesWorks seriesWorks, List<Work> works, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch, TitleSearchResult titleSearch = null)
        {
            var searchSpec = Get<SpecialChapterSearchCriteria>(series, seriesWorks, works, monitoredOnly, userInvokedSearch, interactiveSearch);
            searchSpec.ChapterQueryTitles = searchSpec.CleanSceneTitles.ToArray();

            return DeDupeDecisions(await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec, titleSearch));
        }

        private async Task<TitleSearchResult> SearchTitle(Series series, SeriesWorks seriesWorks, List<Work> works, bool monitoredOnly, bool userInvokedSearch)
        {
            var searchSpec = Get<SpecialChapterSearchCriteria>(series, seriesWorks, works, monitoredOnly, userInvokedSearch, false);
            searchSpec.SinglePage = true;
            searchSpec.ChapterQueryTitles = searchSpec.CleanSceneTitles.ToArray();

            var indexers = GetIndexers(searchSpec).Where(i => i.Protocol == DownloadProtocol.Usenet).ToList();

            _logger.ProgressInfo("Searching usenet indexers by title for {0}. {1} active indexers", searchSpec, indexers.Count);

            var batch = await Task.WhenAll(indexers.Select(indexer => DispatchIndexer(i => i.Fetch(searchSpec), indexer, searchSpec)));
            var completeIndexerIds = searchSpec.CompleteIndexerIds.Keys.ToHashSet();
            var releases = batch.SelectMany(x => x).Where(r => completeIndexerIds.Contains(r.IndexerId)).ToList();

            _logger.ProgressDebug("Total of {0} reports were found for {1} from {2} complete indexers", releases.Count, searchSpec, completeIndexerIds.Count);

            return new TitleSearchResult(releases, completeIndexerIds);
        }

        private async Task<List<DownloadDecision>> SearchSequentialVolume(Series series, SeriesWorks seriesWorks, Work volume, List<Work> works, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var downloadDecisions = new List<DownloadDecision>();
            var chapters = works.Where(w => w.Kind != WorkKind.Volume).ToList();

            var chaptersToSearch = chapters
                .Where(ep => interactiveSearch || !monitoredOnly || ep.Monitored)
                .Where(ep => !ep.ReleaseDateUtc.HasValue || ep.ReleaseDateUtc.Value.Before(DateTime.UtcNow))
                .ToList();

            var allChaptersReleasedOrReleasingSoon = seriesWorks.GetChildren(volume).Where(w => w.Kind != WorkKind.Volume).All(ep => !ep.ReleaseDateUtc.HasValue || !ep.ReleaseDateUtc.Value.After(DateTime.UtcNow.AddHours(24)));

            if (volume.HasNumber)
            {
                var searchSpec = Get<SequentialVolumeSearchCriteria>(series, seriesWorks, works, monitoredOnly, userInvokedSearch, interactiveSearch);
                searchSpec.VolumeNumber = (int)(volume.EffectiveNumber ?? 0);

                downloadDecisions.AddRange(await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec));
            }
            else
            {
                downloadDecisions.AddRange(await SearchSeriesTitle(series, seriesWorks, works, monitoredOnly, userInvokedSearch, interactiveSearch));
            }

            if (allChaptersReleasedOrReleasingSoon)
            {
                return DeDupeDecisions(downloadDecisions);
            }

            TitleSearchResult titleSearch = null;

            if (!interactiveSearch && chaptersToSearch.Count > 1)
            {
                titleSearch = await SearchTitle(series, seriesWorks, chaptersToSearch, monitoredOnly, userInvokedSearch);
            }

            foreach (var chapter in chaptersToSearch)
            {
                downloadDecisions.AddRange(await SearchSequential(series, seriesWorks, chapter, monitoredOnly, userInvokedSearch, interactiveSearch, true, titleSearch));
            }

            return DeDupeDecisions(downloadDecisions);
        }

        private async Task<List<DownloadDecision>> SearchChronologicalVolume(Series series, List<Work> works, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var downloadDecisions = new List<DownloadDecision>();

            var chaptersToSearch = works
                .Where(w => w.Kind != WorkKind.Volume)
                .Where(ep => interactiveSearch || !monitoredOnly || ep.Monitored)
                .Where(ep => ep.ReleaseDate.IsNotNullOrWhiteSpace() && !ep.HasPartialReleaseDate)
                .ToList();

            foreach (var yearGroup in chaptersToSearch.GroupBy(v => DateTime.ParseExact(v.ReleaseDate, Work.RELEASE_DATE_FORMAT, CultureInfo.InvariantCulture).Year))
            {
                var yearChapters = yearGroup.ToList();

                if (yearChapters.Count > 1)
                {
                    var searchSpec = Get<ChronologicalVolumeSearchCriteria>(series, null, yearChapters, monitoredOnly, userInvokedSearch, interactiveSearch);
                    searchSpec.Year = yearGroup.Key;

                    downloadDecisions.AddRange(await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec));
                }
                else
                {
                    downloadDecisions.AddRange(await SearchChronological(series, yearChapters.First(), monitoredOnly, userInvokedSearch, interactiveSearch));
                }
            }

            return DeDupeDecisions(downloadDecisions);
        }

        private TSpec Get<TSpec>(Series series, SeriesWorks seriesWorks, List<Work> works, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
            where TSpec : SearchCriteriaBase, new()
        {
            var spec = new TSpec();

            spec.Series = series;
            spec.Works = works;
            spec.SeriesWorks = seriesWorks ?? _workService.GetSeriesWorks(series.Id);
            spec.MonitoredChaptersOnly = monitoredOnly;
            spec.UserInvokedSearch = userInvokedSearch;
            spec.InteractiveSearch = interactiveSearch;

            var wantedLanguages = _qualityProfileService.GetAcceptableLanguages(series.QualityProfileId, series.OriginalLanguage);
            var alternativeTitles = _alternativeTitleService.GetAllTitlesForSeries(series.Id);

            var queryTitles = new List<SceneTitle>
            {
                new SceneTitle(series.Title, series.Language),
                new SceneTitle(alternativeTitles.FirstOrDefault(t => t.TitleType == AlternativeTitleType.Romanized && t.Language == series.OriginalLanguage)?.Title, series.OriginalLanguage),
                new SceneTitle(
                    (alternativeTitles.FirstOrDefault(t => t.TitleType == AlternativeTitleType.Native && t.Language == series.OriginalLanguage) ??
                     alternativeTitles.FirstOrDefault(t => t.TitleType is not AlternativeTitleType.Romanized and not AlternativeTitleType.Abbreviation && t.Language == series.OriginalLanguage))?.Title,
                    series.OriginalLanguage)
            };

            foreach (var language in wantedLanguages.Prepend(Language.English).Append(series.Language).Distinct())
            {
                queryTitles.Add(new SceneTitle(alternativeTitles.FirstOrDefault(t => t.Language == language && t.TitleType is not AlternativeTitleType.Romanized and not AlternativeTitleType.Abbreviation)?.Title, language));
            }

            spec.SceneTitleLanguages = queryTitles.Where(t => t.Title.IsNotNullOrWhiteSpace()).Distinct().ToList();
            spec.SceneTitles = spec.SceneTitleLanguages.Select(t => t.Title).Distinct(StringComparer.InvariantCultureIgnoreCase).ToList();

            return spec;
        }

        private List<IIndexer> GetIndexers(SearchCriteriaBase criteriaBase)
        {
            var indexers = criteriaBase.InteractiveSearch ?
                _indexerFactory.InteractiveSearchEnabled() :
                _indexerFactory.AutomaticSearchEnabled();

            return indexers.Where(i => i.Definition.Tags.Empty() || i.Definition.Tags.Intersect(criteriaBase.Series.Tags).Any()).ToList();
        }

        private async Task<List<DownloadDecision>> Dispatch(Func<IIndexer, Task<IList<ReleaseInfo>>> searchAction, SearchCriteriaBase criteriaBase, TitleSearchResult titleSearch = null)
        {
            var indexers = GetIndexers(criteriaBase).Where(i => titleSearch == null || !titleSearch.CompleteIndexerIds.Contains(i.Definition.Id)).ToList();

            _logger.ProgressInfo("Searching indexers for {0}. {1} active indexers", criteriaBase, indexers.Count);

            var tasks = indexers.Select(indexer => DispatchIndexer(searchAction, indexer, criteriaBase));

            var batch = await Task.WhenAll(tasks);

            var reports = batch.SelectMany(x => x).Concat(titleSearch?.Releases ?? Enumerable.Empty<ReleaseInfo>()).ToList();

            _logger.ProgressDebug("Total of {0} reports were found for {1} from {2} indexers", reports.Count, criteriaBase, indexers.Count);

            if (indexers.Any() || titleSearch?.CompleteIndexerIds.Count > 0)
            {
                var lastSearchTime = DateTime.UtcNow;
                _logger.Debug("Setting last search time to: {0}", lastSearchTime);

                criteriaBase.Works.ForEach(e => e.LastSearchTime = lastSearchTime);
                _workService.UpdateLastSearchTime(criteriaBase.Works);
            }

            return _makeDownloadDecision.GetSearchDecision(reports, criteriaBase).ToList();
        }

        private async Task<IList<ReleaseInfo>> DispatchIndexer(Func<IIndexer, Task<IList<ReleaseInfo>>> searchAction, IIndexer indexer, SearchCriteriaBase criteriaBase)
        {
            try
            {
                return await searchAction(indexer);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error while searching for {0}", criteriaBase);
            }

            return Array.Empty<ReleaseInfo>();
        }

        private List<DownloadDecision> DeDupeDecisions(List<DownloadDecision> decisions)
        {
            return decisions.GroupBy(d => d.RemoteWork.Release.Guid)
                .Select(d => d.OrderBy(v => v.Rejections.Count()).ThenBy(v => v.RemoteWork?.Release?.IndexerPriority ?? IndexerDefinition.DefaultPriority).First())
                .ToList();
        }
    }
}
