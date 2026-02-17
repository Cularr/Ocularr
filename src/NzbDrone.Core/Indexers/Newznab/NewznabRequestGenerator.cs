using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Common.Instrumentation;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.ThingiProvider;

namespace NzbDrone.Core.Indexers.Newznab
{
    public class NewznabRequestGenerator : IIndexerRequestGenerator
    {
        private readonly Logger _logger;
        private readonly INewznabCapabilitiesProvider _capabilitiesProvider;
        private readonly IExternalLinkService _externalLinkService;

        public ProviderDefinition Definition { get; set; }
        public int MaxPages { get; set; }
        public int PageSize { get; set; }
        public NewznabSettings Settings { get; set; }

        public NewznabRequestGenerator(INewznabCapabilitiesProvider capabilitiesProvider, IExternalLinkService externalLinkService)
        {
            _logger = NzbDroneLogger.GetLogger(GetType());
            _capabilitiesProvider = capabilitiesProvider;
            _externalLinkService = externalLinkService;

            MaxPages = 30;
            PageSize = 100;
        }

        // Used for sequential (absolute chapter number) searches
        private bool SupportsSearch
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.SupportedSearchParameters != null &&
                       capabilities.SupportedSearchParameters.Contains("q");
            }
        }

        // Used for standard/daily
        private bool SupportsTvQuerySearch
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.SupportedComicSearchParameters != null &&
                       capabilities.SupportedComicSearchParameters.Contains("q");
            }
        }

        // Used for standard/daily
        private bool SupportsTvTitleSearch
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.SupportedComicSearchParameters != null &&
                       capabilities.SupportedComicSearchParameters.Contains("title");
            }
        }

        // Combines 'SupportsTvQuerySearch' and 'SupportsTvTitleSearch'
        private bool SupportsTvTextSearches
        {
            get
            {
                return SupportsTvQuerySearch || SupportsTvTitleSearch;
            }
        }

        private bool SupportsBakaSearch
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.SupportedComicSearchParameters != null &&
                       capabilities.SupportedComicSearchParameters.Contains("bakaId");
            }
        }

        private bool SupportsImdbSearch
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.SupportedComicSearchParameters != null &&
                       capabilities.SupportedComicSearchParameters.Contains("imdbid");
            }
        }

        private bool SupportsTvRageSearch
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.SupportedComicSearchParameters != null &&
                       capabilities.SupportedComicSearchParameters.Contains("rid");
            }
        }

        private bool SupportsTvMazeSearch
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.SupportedComicSearchParameters != null &&
                       capabilities.SupportedComicSearchParameters.Contains("tvmazeid");
            }
        }

        private bool SupportsTmdbSearch
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.SupportedComicSearchParameters != null &&
                       capabilities.SupportedComicSearchParameters.Contains("tmdbid");
            }
        }

        // Combines all ID based searches
        private bool SupportsTvIdSearches
        {
            get
            {
                return SupportsBakaSearch || SupportsImdbSearch || SupportsTvRageSearch || SupportsTvMazeSearch || SupportsTmdbSearch;
            }
        }

        private bool SupportsVolumeSearch
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.SupportedComicSearchParameters != null &&
                       capabilities.SupportedComicSearchParameters.Contains("volume");
            }
        }

        private bool SupportsChapterSearch
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.SupportedComicSearchParameters != null &&
                       capabilities.SupportedComicSearchParameters.Contains("volume") &&
                       capabilities.SupportedComicSearchParameters.Contains("ep");
            }
        }

        private bool SupportsAggregatedIdSearch
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.SupportsAggregateIdSearch;
            }
        }

        private string TextSearchEngine
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.TextSearchEngine;
            }
        }

        private string TvTextSearchEngine
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.ComicTextSearchEngine;
            }
        }

        public virtual IndexerPageableRequestChain GetRecentRequests()
        {
            var pageableRequests = new IndexerPageableRequestChain();

            var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

            if (capabilities.SupportedComicSearchParameters != null)
            {
                pageableRequests.Add(GetPagedRequests(MaxPages, Settings.Categories.Concat(Settings.MangaCategories), "tvsearch", ""));
            }
            else if (capabilities.SupportedSearchParameters != null)
            {
                pageableRequests.Add(GetPagedRequests(MaxPages, Settings.MangaCategories, "search", ""));
            }

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(SingleChapterSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            if (!SupportsChapterSearch)
            {
                _logger.Debug("Indexer capabilities lacking volume & ep query parameters, no Standard series search possible: {0}", Definition.Name);

                return pageableRequests;
            }

            if (!SupportsTvTextSearches && !SupportsTvIdSearches)
            {
                _logger.Debug("Indexer capabilities lacking q, title, bakaid, imdbid, rid and tvmazeid parameters, no Standard series search possible: {0}", Definition.Name);

                return pageableRequests;
            }

            var categories = GetSearchCategories(searchCriteria);

            if (searchCriteria.SearchMode.HasFlag(SearchMode.SearchID) || searchCriteria.SearchMode == SearchMode.Default)
            {
                AddTvIdPageableRequests(pageableRequests,
                    categories,
                    searchCriteria,
                    $"&volume={NewznabifyVolumeNumber(searchCriteria.VolumeNumber)}&ep={searchCriteria.ChapterNumber}");
            }

            if (searchCriteria.SearchMode.HasFlag(SearchMode.SearchTitle))
            {
                AddTitlePageableRequests(pageableRequests,
                    categories,
                    searchCriteria,
                    $"&volume={NewznabifyVolumeNumber(searchCriteria.VolumeNumber)}&ep={searchCriteria.ChapterNumber}");
            }

            pageableRequests.AddTier();

            if (searchCriteria.SearchMode == SearchMode.Default)
            {
                AddTitlePageableRequests(pageableRequests,
                    categories,
                    searchCriteria,
                    $"&volume={NewznabifyVolumeNumber(searchCriteria.VolumeNumber)}&ep={searchCriteria.ChapterNumber}");
            }

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(VolumeSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            if (!SupportsVolumeSearch)
            {
                _logger.Debug("Indexer capabilities lacking volume query parameter, no Standard series search possible: {0}", Definition.Name);

                return pageableRequests;
            }

            if (!SupportsTvTextSearches && !SupportsTvIdSearches)
            {
                _logger.Debug("Indexer capabilities lacking q, title, bakaid, imdbid, rid and tvmazeid parameters, no Standard series search possible: {0}", Definition.Name);

                return pageableRequests;
            }

            if (searchCriteria.SearchMode.HasFlag(SearchMode.SearchID) || searchCriteria.SearchMode == SearchMode.Default)
            {
                AddTvIdPageableRequests(pageableRequests,
                    Settings.Categories,
                    searchCriteria,
                    $"&volume={NewznabifyVolumeNumber(searchCriteria.VolumeNumber)}");
            }

            if (searchCriteria.SearchMode.HasFlag(SearchMode.SearchTitle))
            {
                AddTitlePageableRequests(pageableRequests,
                    Settings.Categories,
                    searchCriteria,
                    $"&volume={NewznabifyVolumeNumber(searchCriteria.VolumeNumber)}");
            }

            pageableRequests.AddTier();

            if (searchCriteria.SearchMode == SearchMode.Default)
            {
                AddTitlePageableRequests(pageableRequests,
                    Settings.Categories,
                    searchCriteria,
                    $"&volume={NewznabifyVolumeNumber(searchCriteria.VolumeNumber)}");
            }

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(DailyChapterSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            if (!SupportsChapterSearch)
            {
                _logger.Debug("Indexer capabilities lacking volume & ep query parameters, no Daily series search possible: {0}", Definition.Name);

                return pageableRequests;
            }

            if (!SupportsTvTextSearches && !SupportsTvIdSearches)
            {
                _logger.Debug("Indexer capabilities lacking q, title, bakaid, imdbid, rid and tvmazeid parameters, no Daily series search possible: {0}", Definition.Name);

                return pageableRequests;
            }

            if (searchCriteria.SearchMode.HasFlag(SearchMode.SearchID) || searchCriteria.SearchMode == SearchMode.Default)
            {
                AddTvIdPageableRequests(pageableRequests,
                    Settings.Categories,
                    searchCriteria,
                    $"&volume={searchCriteria.ReleaseDate:yyyy}&ep={searchCriteria.ReleaseDate:MM}/{searchCriteria.ReleaseDate:dd}");
            }

            if (searchCriteria.SearchMode.HasFlag(SearchMode.SearchTitle))
            {
                AddTitlePageableRequests(pageableRequests,
                    Settings.Categories,
                    searchCriteria,
                    $"&volume={searchCriteria.ReleaseDate:yyyy}&ep={searchCriteria.ReleaseDate:MM}/{searchCriteria.ReleaseDate:dd}");
            }

            pageableRequests.AddTier();

            if (searchCriteria.SearchMode == SearchMode.Default)
            {
                AddTitlePageableRequests(pageableRequests,
                    Settings.Categories,
                    searchCriteria,
                    $"&volume={searchCriteria.ReleaseDate:yyyy}&ep={searchCriteria.ReleaseDate:MM}/{searchCriteria.ReleaseDate:dd}");
            }

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(DailyVolumeSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            if (!SupportsChapterSearch)
            {
                _logger.Debug("Indexer capabilities lacking volume query parameter, no Daily series search possible: {0}", Definition.Name);

                return pageableRequests;
            }

            if (!SupportsTvTextSearches && !SupportsTvIdSearches)
            {
                _logger.Debug("Indexer capabilities lacking q, title, bakaid, imdbid, rid and tvmazeid parameters, no Daily series search possible: {0}", Definition.Name);

                return pageableRequests;
            }

            if (searchCriteria.SearchMode.HasFlag(SearchMode.SearchID) || searchCriteria.SearchMode == SearchMode.Default)
            {
                AddTvIdPageableRequests(pageableRequests,
                    Settings.Categories,
                    searchCriteria,
                    $"&volume={searchCriteria.Year}");
            }

            if (searchCriteria.SearchMode.HasFlag(SearchMode.SearchTitle))
            {
                AddTitlePageableRequests(pageableRequests,
                    Settings.Categories,
                    searchCriteria,
                    $"&volume={searchCriteria.Year}");
            }

            pageableRequests.AddTier();

            if (searchCriteria.SearchMode == SearchMode.Default)
            {
                AddTitlePageableRequests(pageableRequests,
                    Settings.Categories,
                    searchCriteria,
                    $"&volume={searchCriteria.Year}");
            }

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(SequentialChapterSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            if (SupportsSearch)
            {
                var categories = GetSearchCategories(searchCriteria);

                AddTvIdPageableRequests(pageableRequests,
                    categories,
                    searchCriteria,
                    $"&q={searchCriteria.AbsoluteChapterNumber:00}");

                var includeSequentialFormatSearch = Settings.SequentialFormatSearch &&
                                                       searchCriteria.VolumeNumber > 0 &&
                                                       searchCriteria.ChapterNumber > 0;

                if (includeSequentialFormatSearch && SupportsChapterSearch)
                {
                    AddTvIdPageableRequests(pageableRequests,
                        categories,
                        searchCriteria,
                        $"&volume={NewznabifyVolumeNumber(searchCriteria.VolumeNumber)}&ep={searchCriteria.ChapterNumber}");
                }

                var queryTitles = TextSearchEngine == "raw" ? searchCriteria.AllSceneTitles : searchCriteria.CleanSceneTitles;

                foreach (var queryTitle in queryTitles)
                {
                    pageableRequests.Add(GetPagedRequests(MaxPages,
                        categories,
                        "search",
                        $"&q={NewsnabifyTitle(queryTitle)}+{searchCriteria.AbsoluteChapterNumber:00}"));

                    if (includeSequentialFormatSearch && SupportsChapterSearch)
                    {
                        pageableRequests.Add(GetPagedRequests(MaxPages,
                            categories,
                            "tvsearch",
                            $"&q={NewsnabifyTitle(queryTitle)}&volume={NewznabifyVolumeNumber(searchCriteria.VolumeNumber)}&ep={searchCriteria.ChapterNumber}"));
                    }
                }
            }

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(SequentialVolumeSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            if (!SupportsSearch || searchCriteria.VolumeNumber <= 0)
            {
                return pageableRequests;
            }

            var queryTitles = TextSearchEngine == "raw" ? searchCriteria.AllSceneTitles : searchCriteria.CleanSceneTitles;
            var volumeQueryTitles = TextSearchEngine == "raw" ? searchCriteria.AllVolumeSceneTitles : searchCriteria.CleanVolumeSceneTitles;
            var categories = GetSearchCategories(searchCriteria);

            if (Settings.SequentialFormatSearch)
            {

                AddTvIdPageableRequests(pageableRequests,
                    categories,
                    searchCriteria,
                    $"&volume={NewznabifyVolumeNumber(searchCriteria.VolumeNumber)}");
            }

            foreach (var queryTitle in queryTitles)
            {
                if (volumeQueryTitles.Contains(queryTitle, StringComparer.InvariantCultureIgnoreCase))
                {
                    // A volume title alias already identifies the volume, no need to add a volume number.
                    pageableRequests.Add(GetPagedRequests(MaxPages,
                        categories,
                        "search",
                        $"&q={NewsnabifyTitle(queryTitle)}"));
                }
                else if (Settings.SequentialFormatSearch)
                {
                    pageableRequests.Add(GetPagedRequests(MaxPages,
                        categories,
                        "tvsearch",
                        $"&q={NewsnabifyTitle(queryTitle)}&volume={NewznabifyVolumeNumber(searchCriteria.VolumeNumber)}"));
                }
            }

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(SpecialChapterSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            if (SupportsSearch)
            {
                var categories = GetSearchCategories(searchCriteria);

                foreach (var queryTitle in searchCriteria.ChapterQueryTitles)
                {
                    var query = queryTitle.Replace('+', ' ');
                    query = System.Web.HttpUtility.UrlEncode(query);

                    pageableRequests.Add(GetPagedRequests(MaxPages,
                        categories,
                        "search",
                        $"&q={query}"));
                }
            }

            return pageableRequests;
        }

        private void AddTvIdPageableRequests(IndexerPageableRequestChain chain, IEnumerable<int> categories, SearchCriteriaBase searchCriteria, string parameters)
        {
            var includeBakaSearch = SupportsBakaSearch && searchCriteria.Series.BakaId > 0;
            var imdbId = _externalLinkService.FindBySeriesIdAndName(searchCriteria.Series.Id, "IMDb")?.ExternalId;
            var tvRageId = _externalLinkService.FindBySeriesIdAndName(searchCriteria.Series.Id, "TVRage")?.ExternalId;
            var tvMazeId = _externalLinkService.FindBySeriesIdAndName(searchCriteria.Series.Id, "TVMaze")?.ExternalId;
            var tmdbId = _externalLinkService.FindBySeriesIdAndName(searchCriteria.Series.Id, "TMDB")?.ExternalId;
            var includeImdbSearch = SupportsImdbSearch && imdbId.IsNotNullOrWhiteSpace();
            var includeTvRageSearch = SupportsTvRageSearch && tvRageId.IsNotNullOrWhiteSpace();
            var includeTvMazeSearch = SupportsTvMazeSearch && tvMazeId.IsNotNullOrWhiteSpace();
            var includeTmdbSearch = SupportsTmdbSearch && tmdbId.IsNotNullOrWhiteSpace();

            if (SupportsAggregatedIdSearch && (includeBakaSearch || includeTvRageSearch || includeTvMazeSearch || includeTmdbSearch))
            {
                var ids = "";

                if (includeBakaSearch)
                {
                    ids += "&bakaId=" + searchCriteria.Series.BakaId;
                }

                if (includeImdbSearch)
                {
                    ids += "&imdbid=" + imdbId;
                }

                if (includeTvRageSearch)
                {
                    ids += "&rid=" + tvRageId;
                }

                if (includeTvMazeSearch)
                {
                    ids += "&tvmazeid=" + tvMazeId;
                }

                if (includeTmdbSearch)
                {
                    ids += "&tmdbid=" + tmdbId;
                }

                chain.Add(GetPagedRequests(MaxPages, categories, "tvsearch", ids + parameters));
            }
            else
            {
                if (includeBakaSearch)
                {
                    chain.Add(GetPagedRequests(MaxPages,
                        categories,
                        "tvsearch",
                        $"&bakaId={searchCriteria.Series.BakaId}{parameters}"));
                }
                else if (includeImdbSearch)
                {
                    chain.Add(GetPagedRequests(MaxPages,
                        categories,
                        "tvsearch",
                        $"&imdbid={imdbId}{parameters}"));
                }
                else if (includeTvRageSearch)
                {
                    chain.Add(GetPagedRequests(MaxPages,
                        categories,
                        "tvsearch",
                        $"&rid={tvRageId}{parameters}"));
                }
                else if (includeTvMazeSearch)
                {
                    chain.Add(GetPagedRequests(MaxPages,
                        categories,
                        "tvsearch",
                        $"&tvmazeid={tvMazeId}{parameters}"));
                }
                else if (includeTmdbSearch)
                {
                    chain.Add(GetPagedRequests(MaxPages,
                        categories,
                        "tvsearch",
                        $"&tmdbid={tmdbId}{parameters}"));
                }
            }
        }

        private void AddTitlePageableRequests(IndexerPageableRequestChain chain, IEnumerable<int> categories, SearchCriteriaBase searchCriteria, string parameters)
        {
            if (SupportsTvTitleSearch)
            {
                foreach (var searchTerm in searchCriteria.SceneTitles)
                {
                    chain.Add(GetPagedRequests(MaxPages,
                        Settings.Categories,
                        "tvsearch",
                        $"&title={Uri.EscapeDataString(searchTerm)}{parameters}"));
                }
            }
            else if (SupportsTvQuerySearch)
            {
                var queryTitles = TvTextSearchEngine == "raw" ? searchCriteria.AllSceneTitles : searchCriteria.CleanSceneTitles;
                foreach (var queryTitle in queryTitles)
                {
                    chain.Add(GetPagedRequests(MaxPages,
                        Settings.Categories,
                        "tvsearch",
                        $"&q={NewsnabifyTitle(queryTitle)}{parameters}"));
                }
            }
        }

        private IEnumerable<IndexerRequest> GetPagedRequests(int maxPages, IEnumerable<int> categories, string searchType, string parameters)
        {
            if (categories.Empty())
            {
                yield break;
            }

            var categoriesQuery = string.Join(",", categories.Distinct());

            var baseUrl =
                $"{Settings.BaseUrl.TrimEnd('/')}{Settings.ApiPath.TrimEnd('/')}?t={searchType}&cat={categoriesQuery}&extended=1{Settings.AdditionalParameters}";

            if (Settings.ApiKey.IsNotNullOrWhiteSpace())
            {
                baseUrl += "&apikey=" + Settings.ApiKey;
            }

            if (PageSize == 0)
            {
                yield return new IndexerRequest($"{baseUrl}{parameters}", HttpAccept.Rss);
            }
            else
            {
                for (var page = 0; page < maxPages; page++)
                {
                    yield return new IndexerRequest($"{baseUrl}&offset={page * PageSize}&limit={PageSize}{parameters}", HttpAccept.Rss);
                }
            }
        }

        private static string NewsnabifyTitle(string title)
        {
            title = title.Replace("+", " ");
            return Uri.EscapeDataString(title);
        }

        // Temporary workaround for NNTMux considering volume=0 -> null. '00' should work on existing newznab indexers.
        private static string NewznabifyVolumeNumber(int volumeNumber)
        {
            return volumeNumber == 0 ? "00" : volumeNumber.ToString();
        }

        private IList<int> GetSearchCategories(SearchCriteriaBase searchCriteria)
        {
            // Select indexer categories based on the series content type, not its ordering.
            // Manga, Manhwa, Manhua, Doujinshi → MangaCategories (manga-family indexer bucket).
            // Comic, OneShot, Unknown → general Categories.
            var comicType = searchCriteria.Series?.ComicType ?? SeriesType.Unknown;
            return comicType is SeriesType.Manga or SeriesType.Manhwa or SeriesType.Manhua or SeriesType.Doujinshi
                ? Settings.MangaCategories.ToList()
                : Settings.Categories.ToList();
        }
    }
}
