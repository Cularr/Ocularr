using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.IndexerSearch
{
    public interface ISearchForReleases
    {
        Task<List<DownloadDecision>> ChapterSearch(int chapterId, bool userInvokedSearch, bool interactiveSearch);
        Task<List<DownloadDecision>> ChapterSearch(Chapter chapter, bool userInvokedSearch, bool interactiveSearch);
        Task<List<DownloadDecision>> VolumeSearch(int seriesId, int volumeNumber, bool missingOnly, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch);
        Task<List<DownloadDecision>> VolumeSearch(int seriesId, int volumeNumber, List<Chapter> chapters, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch);
    }

    public class ReleaseSearchService : ISearchForReleases
    {
        private readonly IIndexerFactory _indexerFactory;
        private readonly ISceneMappingService _sceneMapping;
        private readonly ISeriesService _seriesService;
        private readonly IChapterService _chapterService;
        private readonly IMakeDownloadDecision _makeDownloadDecision;
        private readonly Logger _logger;

        public ReleaseSearchService(IIndexerFactory indexerFactory,
                                ISceneMappingService sceneMapping,
                                ISeriesService seriesService,
                                IChapterService chapterService,
                                IMakeDownloadDecision makeDownloadDecision,
                                Logger logger)
        {
            _indexerFactory = indexerFactory;
            _sceneMapping = sceneMapping;
            _seriesService = seriesService;
            _chapterService = chapterService;
            _makeDownloadDecision = makeDownloadDecision;
            _logger = logger;
        }

        public async Task<List<DownloadDecision>> ChapterSearch(int chapterId, bool userInvokedSearch, bool interactiveSearch)
        {
            var chapter = _chapterService.GetChapter(chapterId);

            return await ChapterSearch(chapter, userInvokedSearch, interactiveSearch);
        }

        public async Task<List<DownloadDecision>> ChapterSearch(Chapter chapter, bool userInvokedSearch, bool interactiveSearch)
        {
            var series = _seriesService.GetSeries(chapter.SeriesId);

            if (series.Ordering == Order.Chronological)
            {
                if (string.IsNullOrWhiteSpace(chapter.ReleaseDate))
                {
                    _logger.Error("Daily chapter is missing an air date. Try refreshing the series info.");
                    throw new SearchFailedException("Air date is missing");
                }

                return await SearchDaily(series, chapter, false, userInvokedSearch, interactiveSearch);
            }

            if (series.Ordering == Order.Sequential)
            {
                if (chapter.VolumeNumber == 0 &&
                    chapter.SceneAbsoluteChapterNumber == null &&
                    chapter.AbsoluteChapterNumber == null)
                {
                    // Search for special chapters in volume 0 that don't have absolute chapter numbers
                    return await SearchSpecial(series, new List<Chapter> { chapter }, false, userInvokedSearch, interactiveSearch);
                }

                return await SearchSequential(series, chapter, false, userInvokedSearch, interactiveSearch);
            }

            if (chapter.VolumeNumber == 0)
            {
                // Search for special chapters in volume 0
                return await SearchSpecial(series, new List<Chapter> { chapter }, false, userInvokedSearch, interactiveSearch);
            }

            return await SearchSingle(series, chapter, false, userInvokedSearch, interactiveSearch);
        }

        public async Task<List<DownloadDecision>> VolumeSearch(int seriesId, int volumeNumber, bool missingOnly, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var chapters = _chapterService.GetChaptersByVolume(seriesId, volumeNumber);

            if (missingOnly)
            {
                chapters = chapters.Where(e => !e.HasFile).ToList();
            }

            if (chapters.Count == 0)
            {
                _logger.Debug("No wanted chapters found for volume {0}", volumeNumber);
                return new List<DownloadDecision>();
            }

            return await VolumeSearch(seriesId, volumeNumber, chapters, monitoredOnly, userInvokedSearch, interactiveSearch);
        }

        public async Task<List<DownloadDecision>> VolumeSearch(int seriesId, int volumeNumber, List<Chapter> chapters, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var series = _seriesService.GetSeries(seriesId);

            if (series.Ordering == Order.Sequential)
            {
                return await SearchSequentialVolume(series, chapters, monitoredOnly, userInvokedSearch, interactiveSearch);
            }

            if (series.Ordering == Order.Chronological)
            {
                return await SearchDailyVolume(series, chapters, monitoredOnly, userInvokedSearch, interactiveSearch);
            }

            var mappings = GetSceneVolumeMappings(series, chapters);

            var downloadDecisions = new List<DownloadDecision>();

            foreach (var mapping in mappings)
            {
                if (mapping.VolumeNumber == 0)
                {
                    // search for special chapters in volume 0
                    downloadDecisions.AddRange(await SearchSpecial(series, mapping.Chapters, monitoredOnly, userInvokedSearch, interactiveSearch));
                    continue;
                }

                if (mapping.Chapters.Count == 1)
                {
                    var searchSpec = Get<SingleChapterSearchCriteria>(series, mapping, monitoredOnly, userInvokedSearch, interactiveSearch);
                    searchSpec.VolumeNumber = mapping.VolumeNumber;
                    searchSpec.ChapterNumber = mapping.ChapterMapping.ChapterNumber;

                    var decisions = await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec);
                    downloadDecisions.AddRange(decisions);
                }
                else
                {
                    var searchSpec = Get<VolumeSearchCriteria>(series, mapping, monitoredOnly, userInvokedSearch, interactiveSearch);
                    searchSpec.VolumeNumber = mapping.VolumeNumber;

                    var decisions = await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec);
                    downloadDecisions.AddRange(decisions);
                }
            }

            return DeDupeDecisions(downloadDecisions);
        }

        private List<SceneVolumeMapping> GetSceneVolumeMappings(Series series, List<Chapter> chapters)
        {
            var dict = new Dictionary<SceneVolumeMapping, SceneVolumeMapping>();

            var sceneMappings = _sceneMapping.FindByBakaId(series.BakaId);

            // Group the chapter by SceneVolumeNumber/VolumeNumber, in 99% of cases this will result in 1 groupedChapter
            var groupedChapters = chapters.ToLookup(v => ((v.SceneVolumeNumber ?? v.VolumeNumber) * 100000) + v.VolumeNumber);

            foreach (var groupedChapter in groupedChapters)
            {
                var chapterMappings = GetSceneChapterMappings(series, groupedChapter.First(), sceneMappings);

                foreach (var chapterMapping in chapterMappings)
                {
                    var volumeMapping = new SceneVolumeMapping
                    {
                        Chapters = groupedChapter.ToList(),
                        ChapterMapping = chapterMapping,
                        SceneTitles = chapterMapping.SceneTitles,
                        VolumeSceneTitles = chapterMapping.VolumeSceneTitles,
                        SearchMode = chapterMapping.SearchMode,
                        VolumeNumber = chapterMapping.VolumeNumber
                    };

                    if (dict.TryGetValue(volumeMapping, out var existing))
                    {
                        existing.Chapters.AddRange(volumeMapping.Chapters);
                        existing.SceneTitles.AddRange(volumeMapping.SceneTitles);
                        existing.VolumeSceneTitles.AddRange(volumeMapping.VolumeSceneTitles);
                    }
                    else
                    {
                        dict[volumeMapping] = volumeMapping;
                    }
                }
            }

            foreach (var item in dict)
            {
                item.Value.Chapters = item.Value.Chapters.Distinct().ToList();
                item.Value.SceneTitles = item.Value.SceneTitles.Distinct(StringComparer.InvariantCultureIgnoreCase).ToList();
                item.Value.VolumeSceneTitles = item.Value.VolumeSceneTitles.Distinct(StringComparer.InvariantCultureIgnoreCase).ToList();
            }

            return dict.Values.ToList();
        }

        private List<SceneChapterMapping> GetSceneChapterMappings(Series series, Chapter chapter)
        {
            var dict = new Dictionary<SceneChapterMapping, SceneChapterMapping>();

            var sceneMappings = _sceneMapping.FindByBakaId(series.BakaId);

            var chapterMappings = GetSceneChapterMappings(series, chapter, sceneMappings);

            foreach (var chapterMapping in chapterMappings)
            {
                if (dict.TryGetValue(chapterMapping, out var existing))
                {
                    existing.SceneTitles.AddRange(chapterMapping.SceneTitles);
                    existing.VolumeSceneTitles.AddRange(chapterMapping.VolumeSceneTitles);
                }
                else
                {
                    dict[chapterMapping] = chapterMapping;
                }
            }

            foreach (var item in dict)
            {
                item.Value.SceneTitles = item.Value.SceneTitles.Distinct(StringComparer.InvariantCultureIgnoreCase).ToList();
                item.Value.VolumeSceneTitles = item.Value.VolumeSceneTitles.Distinct(StringComparer.InvariantCultureIgnoreCase).ToList();
            }

            return dict.Values.ToList();
        }

        private IEnumerable<SceneChapterMapping> GetSceneChapterMappings(Series series, Chapter chapter, List<SceneMapping> sceneMappings)
        {
            var includeGlobal = true;

            foreach (var sceneMapping in sceneMappings)
            {
                // There are two kinds of mappings:
                // - Mapped on Release Volume Number with sceneMapping.SceneVolumeNumber specified and optionally sceneMapping.VolumeNumber. This translates via chapter.SceneVolumeNumber/VolumeNumber to specific chapters.
                // - Mapped on Chapter Volume Number with optionally sceneMapping.VolumeNumber. This translates from chapter.SceneVolumeNumber/VolumeNumber to specific releases. (Filter by chapter.VolumeNumber or globally)

                // TitleType determines which numbering system the mapping uses:
                // - Scene: mapping uses scene numbering (like Sonarr's SceneOrigin != "tvdb")
                // - Other (Alternative, Native, etc.): mapping uses provider/original numbering (like Sonarr's SceneOrigin == "tvdb")
                var ignoreSceneNumbering = sceneMapping.TitleType != TitleType.Scene;
                var mappingSceneVolumeNumber = sceneMapping.SceneVolumeNumber.NonNegative();
                var mappingVolumeNumber = sceneMapping.VolumeNumber.NonNegative();

                // Select scene or baka on the chapter based on whether we ignore scene numbering
                var mappedVolumeNumber = ignoreSceneNumbering ? chapter.VolumeNumber : (chapter.SceneVolumeNumber ?? chapter.VolumeNumber);
                var releaseVolumeNumber = sceneMapping.SceneVolumeNumber.NonNegative() ?? mappedVolumeNumber;

                if (mappingSceneVolumeNumber.HasValue)
                {
                    // Apply the alternative mapping (release to scene/baka)
                    var mappedAltVolumeNumber = sceneMapping.VolumeNumber.NonNegative() ?? sceneMapping.SceneVolumeNumber.NonNegative() ?? mappedVolumeNumber;

                    // Check if the mapping applies to the current volume
                    if (mappedAltVolumeNumber != mappedVolumeNumber)
                    {
                        continue;
                    }
                }
                else
                {
                    // Check if the mapping applies to the current volume
                    if (mappingVolumeNumber.HasValue && mappingVolumeNumber.Value != chapter.VolumeNumber)
                    {
                        continue;
                    }
                }

                if (sceneMapping.SearchTerm == series.Title && sceneMapping.FilterRegex.IsNullOrWhiteSpace())
                {
                    // Disable the implied mapping if we have an explicit mapping by the same name
                    includeGlobal = false;
                }

                var isVolumeTitle = mappingSceneVolumeNumber.HasValue && series.CleanTitle != sceneMapping.SearchTerm.CleanSeriesTitle();

                // By default we do a alt title search in case indexers don't have the release properly indexed.  Services can override this behavior.
                var searchMode = sceneMapping.SearchMode ?? (isVolumeTitle ? SearchMode.SearchTitle : SearchMode.Default);

                var volumeSceneTitles = isVolumeTitle ? new List<string> { sceneMapping.SearchTerm } : new List<string>();

                if (ignoreSceneNumbering)
                {
                    yield return new SceneChapterMapping
                    {
                        Chapter = chapter,
                        SearchMode = searchMode,
                        SceneTitles = [sceneMapping.SearchTerm],
                        VolumeSceneTitles = volumeSceneTitles,
                        VolumeNumber = releaseVolumeNumber,
                        ChapterNumber = chapter.ChapterNumber,
                        AbsoluteChapterNumber = chapter.AbsoluteChapterNumber
                    };
                }
                else
                {
                    yield return new SceneChapterMapping
                    {
                        Chapter = chapter,
                        SearchMode = searchMode,
                        SceneTitles = [sceneMapping.SearchTerm],
                        VolumeSceneTitles = volumeSceneTitles,
                        VolumeNumber = releaseVolumeNumber,
                        ChapterNumber = chapter.SceneChapterNumber ?? chapter.ChapterNumber,
                        AbsoluteChapterNumber = chapter.SceneAbsoluteChapterNumber ?? chapter.AbsoluteChapterNumber
                    };
                }
            }

            if (includeGlobal)
            {
                yield return new SceneChapterMapping
                {
                    Chapter = chapter,
                    SearchMode = SearchMode.Default,
                    SceneTitles = [series.Title],
                    VolumeSceneTitles = new List<string>(),
                    VolumeNumber = chapter.SceneVolumeNumber ?? chapter.VolumeNumber,
                    ChapterNumber = chapter.SceneChapterNumber ?? chapter.ChapterNumber,
                    AbsoluteChapterNumber = chapter.SceneAbsoluteChapterNumber ?? chapter.AbsoluteChapterNumber
                };
            }
        }

        private async Task<List<DownloadDecision>> SearchSingle(Series series, Chapter chapter, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var mappings = GetSceneChapterMappings(series, chapter);

            var downloadDecisions = new List<DownloadDecision>();

            foreach (var mapping in mappings)
            {
                var searchSpec = Get<SingleChapterSearchCriteria>(series, mapping, monitoredOnly, userInvokedSearch, interactiveSearch);
                searchSpec.VolumeNumber = mapping.VolumeNumber;
                searchSpec.ChapterNumber = mapping.ChapterNumber;

                var decisions = await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec);
                downloadDecisions.AddRange(decisions);
            }

            return DeDupeDecisions(downloadDecisions);
        }

        private async Task<List<DownloadDecision>> SearchDaily(Series series, Chapter chapter, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var releaseDate = DateTime.ParseExact(chapter.ReleaseDate, Chapter.RELEASE_DATE_FORMAT, CultureInfo.InvariantCulture);
            var searchSpec = Get<DailyChapterSearchCriteria>(series, new List<Chapter> { chapter }, monitoredOnly, userInvokedSearch, interactiveSearch);
            searchSpec.ReleaseDate = releaseDate;

            var downloadDecisions = await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec);

            return DeDupeDecisions(downloadDecisions);
        }

        private async Task<List<DownloadDecision>> SearchSequential(Series series, Chapter chapter, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch, bool isVolumeSearch = false)
        {
            var searchSpec = Get<SequentialChapterSearchCriteria>(series, new List<Chapter> { chapter }, monitoredOnly, userInvokedSearch, interactiveSearch);

            searchSpec.IsVolumeSearch = isVolumeSearch;

            searchSpec.VolumeNumber = chapter.SceneVolumeNumber ?? chapter.VolumeNumber;
            searchSpec.ChapterNumber = chapter.SceneChapterNumber ?? chapter.ChapterNumber;
            searchSpec.AbsoluteChapterNumber = chapter.SceneAbsoluteChapterNumber ?? chapter.AbsoluteChapterNumber ?? 0;

            var downloadDecisions = await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec);

            return DeDupeDecisions(downloadDecisions);
        }

        private async Task<List<DownloadDecision>> SearchSpecial(Series series, List<Chapter> chapters, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var downloadDecisions = new List<DownloadDecision>();

            var searchSpec = Get<SpecialChapterSearchCriteria>(series, chapters, monitoredOnly, userInvokedSearch, interactiveSearch);

            // build list of queries for each chapter in the form: "<series> <chapter-title>"
            searchSpec.ChapterQueryTitles = chapters.Where(e => !string.IsNullOrWhiteSpace(e.Title))
                                                    .Where(e => interactiveSearch || !monitoredOnly || e.Monitored)
                                                    .SelectMany(e => searchSpec.CleanSceneTitles.Select(title => title + " " + SearchCriteriaBase.GetCleanSceneTitle(e.Title)))
                                                    .Distinct(StringComparer.InvariantCultureIgnoreCase)
                                                    .ToArray();

            downloadDecisions.AddRange(await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec));

            // Search for each chapter by volume/chapter number as well
            foreach (var chapter in chapters)
            {
                // Chapter needs to be monitored if it's not an interactive search
                if (!interactiveSearch && monitoredOnly && !chapter.Monitored)
                {
                    continue;
                }

                downloadDecisions.AddRange(await SearchSingle(series, chapter, monitoredOnly, userInvokedSearch, interactiveSearch));
            }

            return DeDupeDecisions(downloadDecisions);
        }

        private async Task<List<DownloadDecision>> SearchSequentialVolume(Series series, List<Chapter> chapters, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var downloadDecisions = new List<DownloadDecision>();

            // Chapter needs to be monitored if it's not an interactive search
            // and Ensure chapter has an releasedate and has already released
            var chaptersToSearch = chapters
                .Where(ep => interactiveSearch || !monitoredOnly || ep.Monitored)
                .Where(ep => ep.ReleaseDateUtc.HasValue && ep.ReleaseDateUtc.Value.Before(DateTime.UtcNow))
                .ToList();

            var volumeChapters = chapters.Select(e => e.VolumeNumber).Distinct()
                .SelectMany(volumeNumber => _chapterService.GetChaptersByVolume(series.Id, volumeNumber))
                .ToList();

            var allChaptersReleasedOrReleasingSoon = volumeChapters.All(ep => ep.ReleaseDateUtc.HasValue && !ep.ReleaseDateUtc.Value.After(DateTime.UtcNow.AddHours(24)));

            var volumeMappings = GetSceneVolumeMappings(series, chaptersToSearch);

            var volumesToSearch = volumeMappings
                .GroupBy(ep => ep.VolumeNumber)
                .Select(epList => epList.First())
                .ToList();

            foreach (var volume in volumesToSearch)
            {
                var searchSpec = Get<SequentialVolumeSearchCriteria>(series, volume, monitoredOnly, userInvokedSearch, interactiveSearch);
                searchSpec.VolumeNumber = volume.VolumeNumber;

                searchSpec.SceneTitles = volumeMappings
                    .Where(m => m.VolumeNumber == volume.VolumeNumber)
                    .SelectMany(m => m.SceneTitles)
                    .Distinct(StringComparer.InvariantCultureIgnoreCase)
                    .ToList();

                searchSpec.VolumeSceneTitles = volumeMappings
                    .Where(m => m.VolumeNumber == volume.VolumeNumber)
                    .SelectMany(m => m.VolumeSceneTitles)
                    .Distinct(StringComparer.InvariantCultureIgnoreCase)
                    .ToList();

                var decisions = await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec);
                downloadDecisions.AddRange(decisions);
            }

            foreach (var chapter in chaptersToSearch.Where(ep => !allChaptersReleasedOrReleasingSoon))
            {
                downloadDecisions.AddRange(await SearchSequential(series, chapter, monitoredOnly, userInvokedSearch, interactiveSearch, true));
            }

            return DeDupeDecisions(downloadDecisions);
        }

        private async Task<List<DownloadDecision>> SearchDailyVolume(Series series, List<Chapter> chapters, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var downloadDecisions = new List<DownloadDecision>();

            // Chapter needs to be monitored if it's not an interactive search
            // and Ensure chapter has an releasedate
            var chaptersToSearch = chapters
                .Where(ep => interactiveSearch || !monitoredOnly || ep.Monitored)
                .Where(ep => ep.ReleaseDate.IsNotNullOrWhiteSpace())
                .ToList();

            foreach (var yearGroup in chaptersToSearch.GroupBy(v => DateTime.ParseExact(v.ReleaseDate, Chapter.RELEASE_DATE_FORMAT, CultureInfo.InvariantCulture).Year))
            {
                var yearChapters = yearGroup.ToList();

                if (yearChapters.Count > 1)
                {
                    var searchSpec = Get<DailyVolumeSearchCriteria>(series, yearChapters, monitoredOnly, userInvokedSearch, interactiveSearch);
                    searchSpec.Year = yearGroup.Key;

                    downloadDecisions.AddRange(await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec));
                }
                else
                {
                    downloadDecisions.AddRange(await SearchDaily(series, yearChapters.First(), monitoredOnly, userInvokedSearch, interactiveSearch));
                }
            }

            return DeDupeDecisions(downloadDecisions);
        }

        private TSpec Get<TSpec>(Series series, List<Chapter> chapters, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
            where TSpec : SearchCriteriaBase, new()
        {
            var spec = new TSpec();

            spec.Series = series;
            spec.SceneTitles = _sceneMapping.GetSceneNames(series.BakaId,
                                                           chapters.Select(e => e.VolumeNumber).Distinct().ToList(),
                                                           chapters.Select(e => e.SceneVolumeNumber ?? e.VolumeNumber).Distinct().ToList());

            spec.Chapters = chapters;
            spec.MonitoredChaptersOnly = monitoredOnly;
            spec.UserInvokedSearch = userInvokedSearch;
            spec.InteractiveSearch = interactiveSearch;

            if (!spec.SceneTitles.Contains(series.Title, StringComparer.InvariantCultureIgnoreCase))
            {
                spec.SceneTitles.Add(series.Title);
            }

            return spec;
        }

        private TSpec Get<TSpec>(Series series, SceneChapterMapping mapping, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
            where TSpec : SearchCriteriaBase, new()
        {
            var spec = new TSpec();

            spec.Series = series;
            spec.SceneTitles = mapping.SceneTitles;
            spec.SearchMode = mapping.SearchMode;

            spec.Chapters = new List<Chapter> { mapping.Chapter };
            spec.MonitoredChaptersOnly = monitoredOnly;
            spec.UserInvokedSearch = userInvokedSearch;
            spec.InteractiveSearch = interactiveSearch;

            return spec;
        }

        private TSpec Get<TSpec>(Series series, SceneVolumeMapping mapping, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
            where TSpec : SearchCriteriaBase, new()
        {
            var spec = new TSpec();

            spec.Series = series;
            spec.SceneTitles = mapping.SceneTitles;
            spec.SearchMode = mapping.SearchMode;

            spec.Chapters = mapping.Chapters;
            spec.MonitoredChaptersOnly = monitoredOnly;
            spec.UserInvokedSearch = userInvokedSearch;
            spec.InteractiveSearch = interactiveSearch;

            return spec;
        }

        private async Task<List<DownloadDecision>> Dispatch(Func<IIndexer, Task<IList<ReleaseInfo>>> searchAction, SearchCriteriaBase criteriaBase)
        {
            var indexers = criteriaBase.InteractiveSearch ?
                _indexerFactory.InteractiveSearchEnabled() :
                _indexerFactory.AutomaticSearchEnabled();

            // Filter indexers to untagged indexers and indexers with intersecting tags
            indexers = indexers.Where(i => i.Definition.Tags.Empty() || i.Definition.Tags.Intersect(criteriaBase.Series.Tags).Any()).ToList();

            _logger.ProgressInfo("Searching indexers for {0}. {1} active indexers", criteriaBase, indexers.Count);

            var tasks = indexers.Select(indexer => DispatchIndexer(searchAction, indexer, criteriaBase));

            var batch = await Task.WhenAll(tasks);

            var reports = batch.SelectMany(x => x).ToList();

            _logger.ProgressDebug("Total of {0} reports were found for {1} from {2} indexers", reports.Count, criteriaBase, indexers.Count);

            // Update the last search time for all chapters if at least 1 indexer was searched.
            if (indexers.Any())
            {
                var lastSearchTime = DateTime.UtcNow;
                _logger.Debug("Setting last search time to: {0}", lastSearchTime);

                criteriaBase.Chapters.ForEach(e => e.LastSearchTime = lastSearchTime);
                _chapterService.UpdateLastSearchTime(criteriaBase.Chapters);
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
            // De-dupe reports by guid so duplicate results aren't returned. Pick the one with the least rejections and higher indexer priority.
            return decisions.GroupBy(d => d.RemoteChapter.Release.Guid)
                .Select(d => d.OrderBy(v => v.Rejections.Count()).ThenBy(v => v.RemoteChapter?.Release?.IndexerPriority ?? IndexerDefinition.DefaultPriority).First())
                .ToList();
        }
    }
}
