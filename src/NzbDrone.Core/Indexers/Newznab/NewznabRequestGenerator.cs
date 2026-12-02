using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Common.Instrumentation;
using NzbDrone.Core.Comic;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.ThingiProvider;

namespace NzbDrone.Core.Indexers.Newznab
{
    public class NewznabRequestGenerator : IIndexerRequestGenerator
    {
        private readonly Logger _logger;
        private readonly INewznabCapabilitiesProvider _capabilitiesProvider;
        private readonly ISeriesExternalLinkService _seriesExternalLinkService;

        public ProviderDefinition Definition { get; set; }
        public int MaxPages { get; set; }
        public int PageSize { get; set; }
        public NewznabSettings Settings { get; set; }

        public NewznabRequestGenerator(INewznabCapabilitiesProvider capabilitiesProvider, ISeriesExternalLinkService seriesExternalLinkService)
        {
            _logger = NzbDroneLogger.GetLogger(GetType());
            _capabilitiesProvider = capabilitiesProvider;
            _seriesExternalLinkService = seriesExternalLinkService;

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

        // Used for standard/chronological comic searches
        private bool SupportsComicQuerySearch
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.SupportedComicSearchParameters != null &&
                       capabilities.SupportedComicSearchParameters.Contains("q");
            }
        }

        // Used for standard/chronological comic searches
        private bool SupportsComicTitleSearch
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.SupportedComicSearchParameters != null &&
                       capabilities.SupportedComicSearchParameters.Contains("title");
            }
        }

        // Combines 'SupportsComicQuerySearch' and 'SupportsComicTitleSearch'
        private bool SupportsComicTextSearches
        {
            get
            {
                return SupportsComicQuerySearch || SupportsComicTitleSearch;
            }
        }

        private bool SupportsGutterSearch
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.SupportedComicSearchParameters != null &&
                       capabilities.SupportedComicSearchParameters.Contains("gutterid");
            }
        }

        private bool SupportsMalSearch
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.SupportedComicSearchParameters != null &&
                       capabilities.SupportedComicSearchParameters.Contains("malid");
            }
        }

        private bool SupportsAniListSearch
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.SupportedComicSearchParameters != null &&
                       capabilities.SupportedComicSearchParameters.Contains("anilistid");
            }
        }

        private bool SupportsMangaUpdatesSearch
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.SupportedComicSearchParameters != null &&
                       capabilities.SupportedComicSearchParameters.Contains("mangaupdatesid");
            }
        }

        // Combines all ID based searches
        private bool SupportsComicIdSearches
        {
            get
            {
                return SupportsGutterSearch || SupportsMalSearch || SupportsAniListSearch || SupportsMangaUpdatesSearch;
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
                       capabilities.SupportedComicSearchParameters.Contains("ch");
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

        private string ComicTextSearchEngine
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

            if (SupportsVolumeSearch)
            {
                pageableRequests.Add(GetPagedRequests(MaxPages, Settings.Categories.Concat(Settings.MangaCategories), "tvsearch", ""));
            }
            else if (capabilities.SupportedSearchParameters != null)
            {
                pageableRequests.Add(GetPagedRequests(MaxPages, Settings.Categories.Concat(Settings.MangaCategories), "search", ""));
            }

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(SingleChapterSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            if (!SupportsChapterSearch)
            {
                if (SupportsSearch && searchCriteria.ChapterNumber > 0)
                {
                    AddTextRequests(pageableRequests, GetSearchCategories(searchCriteria), GetQueryTitles(searchCriteria), GetChapterSuffixes(searchCriteria.ChapterNumber));
                }

                return pageableRequests;
            }

            if (!SupportsComicTextSearches && !SupportsComicIdSearches)
            {
                _logger.Debug("Indexer capabilities lacking q, title, gutterid, malid, anilistid, mangaupdatesid parameters, no Standard series search possible: {0}", Definition.Name);

                return pageableRequests;
            }

            var categories = GetSearchCategories(searchCriteria);

            AddComicIdPageableRequests(pageableRequests,
                categories,
                searchCriteria,
                $"&volume={NewznabifyVolumeNumber(searchCriteria.VolumeNumber)}&ch={searchCriteria.ChapterNumber.ToString("0.##", CultureInfo.InvariantCulture)}");

            pageableRequests.AddTier();

            AddTitlePageableRequests(pageableRequests,
                categories,
                searchCriteria,
                $"&volume={NewznabifyVolumeNumber(searchCriteria.VolumeNumber)}&ch={searchCriteria.ChapterNumber.ToString("0.##", CultureInfo.InvariantCulture)}");

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(VolumeSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            if (!SupportsVolumeSearch)
            {
                if (SupportsSearch && searchCriteria.VolumeNumber > 0)
                {
                    AddTextVolumeRequests(pageableRequests, GetSearchCategories(searchCriteria), GetQueryTitles(searchCriteria), searchCriteria.VolumeNumber);
                }

                return pageableRequests;
            }

            if (!SupportsComicTextSearches && !SupportsComicIdSearches)
            {
                _logger.Debug("Indexer capabilities lacking q, title, gutterid, malid, anilistid, mangaupdatesid parameters, no Standard series search possible: {0}", Definition.Name);

                return pageableRequests;
            }

            AddComicIdPageableRequests(pageableRequests,
                GetSearchCategories(searchCriteria),
                searchCriteria,
                $"&volume={NewznabifyVolumeNumber(searchCriteria.VolumeNumber)}");

            pageableRequests.AddTier();

            AddTitlePageableRequests(pageableRequests,
                GetSearchCategories(searchCriteria),
                searchCriteria,
                $"&volume={NewznabifyVolumeNumber(searchCriteria.VolumeNumber)}");

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(ChronologicalChapterSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            if (!SupportsChapterSearch)
            {
                _logger.Debug("Indexer capabilities lacking volume & ep query parameters, no chronological series search possible: {0}", Definition.Name);

                return pageableRequests;
            }

            if (!SupportsComicTextSearches && !SupportsComicIdSearches)
            {
                _logger.Debug("Indexer capabilities lacking q, title, gutterid, malid, anilistid, mangaupdatesid parameters, no chronological series search possible: {0}", Definition.Name);

                return pageableRequests;
            }

            AddComicIdPageableRequests(pageableRequests,
                GetSearchCategories(searchCriteria),
                searchCriteria,
                $"&volume={searchCriteria.ReleaseDate:yyyy}&ch={searchCriteria.ReleaseDate:MM}/{searchCriteria.ReleaseDate:dd}");

            pageableRequests.AddTier();

            AddTitlePageableRequests(pageableRequests,
                GetSearchCategories(searchCriteria),
                searchCriteria,
                $"&volume={searchCriteria.ReleaseDate:yyyy}&ch={searchCriteria.ReleaseDate:MM}/{searchCriteria.ReleaseDate:dd}");

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(ChronologicalVolumeSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            if (!SupportsChapterSearch)
            {
                _logger.Debug("Indexer capabilities lacking volume query parameter, no chronological series search possible: {0}", Definition.Name);

                return pageableRequests;
            }

            if (!SupportsComicTextSearches && !SupportsComicIdSearches)
            {
                _logger.Debug("Indexer capabilities lacking q, title, gutterid, malid, anilistid, mangaupdatesid parameters, no chronological series search possible: {0}", Definition.Name);

                return pageableRequests;
            }

            AddComicIdPageableRequests(pageableRequests,
                GetSearchCategories(searchCriteria),
                searchCriteria,
                $"&volume={searchCriteria.Year}");

            pageableRequests.AddTier();

            AddTitlePageableRequests(pageableRequests,
                GetSearchCategories(searchCriteria),
                searchCriteria,
                $"&volume={searchCriteria.Year}");

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(SequentialChapterSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            if (SupportsSearch)
            {
                var categories = GetSearchCategories(searchCriteria);

                var chapterNumbers = GetSequentialChapterNumbers(searchCriteria.ChapterNumber);

                foreach (var chapterNumber in chapterNumbers)
                {
                    AddComicIdPageableRequests(pageableRequests,
                        categories,
                        searchCriteria,
                        $"&q={chapterNumber}");
                }

                var includeSequentialFormatSearch = Settings.SequentialFormatSearch &&
                                                       searchCriteria.VolumeNumber > 0 &&
                                                       searchCriteria.ChapterNumber > 0;

                if (includeSequentialFormatSearch && SupportsChapterSearch)
                {
                    AddComicIdPageableRequests(pageableRequests,
                        categories,
                        searchCriteria,
                        $"&volume={NewznabifyVolumeNumber(searchCriteria.VolumeNumber)}&ch={searchCriteria.ChapterNumber.ToString("0.##", CultureInfo.InvariantCulture)}");
                }

                var queryTitles = GetQueryTitles(searchCriteria);

                foreach (var queryTitle in queryTitles)
                {
                    foreach (var chapterNumber in chapterNumbers)
                    {
                        pageableRequests.Add(GetPagedRequests(MaxPages,
                            categories,
                            "search",
                            $"&q={NewsnabifyTitle(queryTitle)}+{chapterNumber}"));
                    }

                    if (includeSequentialFormatSearch && SupportsChapterSearch)
                    {
                        pageableRequests.Add(GetPagedRequests(MaxPages,
                            categories,
                            "tvsearch",
                            $"&q={NewsnabifyTitle(queryTitle)}&volume={NewznabifyVolumeNumber(searchCriteria.VolumeNumber)}&ch={searchCriteria.ChapterNumber.ToString("0.##", CultureInfo.InvariantCulture)}"));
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

            var queryTitles = GetQueryTitles(searchCriteria);
            var volumeQueryTitles = TextSearchEngine == "raw" ? searchCriteria.AllVolumeSceneTitles : searchCriteria.CleanVolumeSceneTitles;
            var categories = GetSearchCategories(searchCriteria);

            if (Settings.SequentialFormatSearch)
            {
                AddComicIdPageableRequests(pageableRequests,
                    categories,
                    searchCriteria,
                    $"&volume={NewznabifyVolumeNumber(searchCriteria.VolumeNumber)}");
            }

            var numberedTitles = new List<string>();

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
                else if (Settings.SequentialFormatSearch && SupportsVolumeSearch)
                {
                    pageableRequests.Add(GetPagedRequests(MaxPages,
                        categories,
                        "tvsearch",
                        $"&q={NewsnabifyTitle(queryTitle)}&volume={NewznabifyVolumeNumber(searchCriteria.VolumeNumber)}"));
                }
                else
                {
                    numberedTitles.Add(queryTitle);
                }
            }

            if (numberedTitles.Any())
            {
                AddTextVolumeRequests(pageableRequests, categories, numberedTitles, searchCriteria.VolumeNumber);
            }

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(SpecialChapterSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            if (SupportsSearch && searchCriteria.SinglePage)
            {
                if (SupportsComicIdSearches || SupportsChapterSearch)
                {
                    return pageableRequests;
                }

                var categories = GetSearchCategories(searchCriteria);

                foreach (var queryTitle in GetQueryTitles(searchCriteria))
                {
                    pageableRequests.Add(GetPagedRequests(1,
                        categories,
                        "search",
                        $"&q={NewsnabifyTitle(queryTitle)}"));
                }
            }
            else if (SupportsSearch)
            {
                var categories = GetSearchCategories(searchCriteria);

                foreach (var queryTitle in LatinTitles(searchCriteria.ChapterQueryTitles))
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

        private void AddComicIdPageableRequests(IndexerPageableRequestChain chain, IEnumerable<int> categories, SearchCriteriaBase searchCriteria, string parameters)
        {
            var includeGutterSearch = SupportsGutterSearch && searchCriteria.Series.ForeignSeriesId != Guid.Empty;
            var malId = _seriesExternalLinkService.FindBySeriesIdAndName(searchCriteria.Series.Id, "MyAnimeList")?.ExternalId;
            var aniListId = _seriesExternalLinkService.FindBySeriesIdAndName(searchCriteria.Series.Id, "AniList")?.ExternalId;
            var mangaUpdatesId = _seriesExternalLinkService.FindBySeriesIdAndName(searchCriteria.Series.Id, "MangaUpdates")?.ExternalId;
            var includeMalSearch = SupportsMalSearch && malId.IsNotNullOrWhiteSpace();
            var includeAniListSearch = SupportsAniListSearch && aniListId.IsNotNullOrWhiteSpace();
            var includeMangaUpdatesSearch = SupportsMangaUpdatesSearch && mangaUpdatesId.IsNotNullOrWhiteSpace();

            if (SupportsAggregatedIdSearch && (includeGutterSearch || includeMalSearch || includeAniListSearch || includeMangaUpdatesSearch))
            {
                var ids = "";

                if (includeGutterSearch)
                {
                    ids += "&gutterid=" + searchCriteria.Series.ForeignSeriesId;
                }

                if (includeMalSearch)
                {
                    ids += "&malid=" + malId;
                }

                if (includeAniListSearch)
                {
                    ids += "&anilistid=" + aniListId;
                }

                if (includeMangaUpdatesSearch)
                {
                    ids += "&mangaupdatesid=" + mangaUpdatesId;
                }

                chain.Add(GetPagedRequests(MaxPages, categories, "tvsearch", ids + parameters));
            }
            else
            {
                if (includeGutterSearch)
                {
                    chain.Add(GetPagedRequests(MaxPages,
                        categories,
                        "tvsearch",
                        $"&gutterid={searchCriteria.Series.ForeignSeriesId}{parameters}"));
                }
                else if (includeMalSearch)
                {
                    chain.Add(GetPagedRequests(MaxPages,
                        categories,
                        "tvsearch",
                        $"&malid={malId}{parameters}"));
                }
                else if (includeAniListSearch)
                {
                    chain.Add(GetPagedRequests(MaxPages,
                        categories,
                        "tvsearch",
                        $"&anilistid={aniListId}{parameters}"));
                }
                else if (includeMangaUpdatesSearch)
                {
                    chain.Add(GetPagedRequests(MaxPages,
                        categories,
                        "tvsearch",
                        $"&mangaupdatesid={mangaUpdatesId}{parameters}"));
                }
            }
        }

        private void AddTitlePageableRequests(IndexerPageableRequestChain chain, IEnumerable<int> categories, SearchCriteriaBase searchCriteria, string parameters)
        {
            if (SupportsComicTitleSearch)
            {
                foreach (var searchTerm in LatinTitles(searchCriteria.SceneTitles))
                {
                    chain.Add(GetPagedRequests(MaxPages,
                        categories,
                        "tvsearch",
                        $"&title={Uri.EscapeDataString(searchTerm)}{parameters}"));
                }
            }
            else if (SupportsComicQuerySearch)
            {
                var queryTitles = LatinTitles(ComicTextSearchEngine == "raw" ? searchCriteria.AllSceneTitles : searchCriteria.CleanSceneTitles);
                foreach (var queryTitle in queryTitles)
                {
                    chain.Add(GetPagedRequests(MaxPages,
                        categories,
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
            var seriesType = searchCriteria.Series?.SeriesType ?? SeriesType.Unknown;
            return seriesType is SeriesType.Manga or SeriesType.Manhwa or SeriesType.Manhua or SeriesType.Doujinshi && Settings.MangaCategories.Any()
                ? Settings.MangaCategories.ToList()
                : Settings.Categories.ToList();
        }

        private List<string> GetQueryTitles(SearchCriteriaBase searchCriteria)
        {
            return LatinTitles(TextSearchEngine == "raw" ? searchCriteria.AllSceneTitles : searchCriteria.CleanSceneTitles);
        }

        private static List<string> LatinTitles(IEnumerable<string> titles)
        {
            var all = titles.ToList();
            var latin = all.Where(IsLatin).ToList();

            return latin.Any() ? latin : all;
        }

        private static bool IsLatin(string title)
        {
            return title.All(c => !char.IsSurrogate(c) && (!char.IsLetter(c) || c <= '\u024F' || c is >= '\u1E00' and <= '\u1EFF' or >= '\uFF21' and <= '\uFF3A' or >= '\uFF41' and <= '\uFF5A'));
        }

        private static string[] GetChapterSuffixes(decimal chapterNumber)
        {
            var number = chapterNumber.ToString("0.##", CultureInfo.InvariantCulture);
            var padded = chapterNumber.ToString("000.##", CultureInfo.InvariantCulture);

            return number == padded ? [number] : [number, padded];
        }

        private static string[] GetSequentialChapterNumbers(decimal chapterNumber)
        {
            var number = chapterNumber.ToString("00.##", CultureInfo.InvariantCulture);
            var padded = chapterNumber.ToString("000.##", CultureInfo.InvariantCulture);

            return number == padded ? [number] : [number, padded];
        }

        private void AddTextVolumeRequests(IndexerPageableRequestChain chain, IList<int> categories, IList<string> queryTitles, int volumeNumber)
        {
            AddTextRequests(chain, categories, queryTitles, [$"v{volumeNumber:00}", $"vol {volumeNumber:00}"]);

            chain.AddTier();
            AddTextRequests(chain, categories, queryTitles, [string.Empty]);
        }

        private void AddTextRequests(IndexerPageableRequestChain chain, IList<int> categories, IEnumerable<string> queryTitles, IEnumerable<string> suffixes)
        {
            foreach (var queryTitle in queryTitles)
            {
                foreach (var suffix in suffixes)
                {
                    chain.Add(GetPagedRequests(MaxPages,
                        categories,
                        "search",
                        $"&q={NewsnabifyTitle($"{queryTitle} {suffix}".Trim())}"));
                }
            }
        }
    }
}
