using System.Globalization;
using NzbDrone.Core.IndexerSearch.Definitions;

namespace NzbDrone.Core.Indexers.Newznab
{
    public partial class NewznabRequestGenerator
    {
        public virtual IndexerPageableRequestChain GetSearchRequests(ChronologicalChapterSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();
            var categories = GetSearchCategories(searchCriteria);

            if (!SupportsChapterSearch)
            {
                if (SupportsSearch)
                {
                    AddTextRequests(pageableRequests, categories, GetQueryTitles(searchCriteria), [searchCriteria.Year.ToString(CultureInfo.InvariantCulture)]);
                }
                else
                {
                    _logger.Debug("Indexer capabilities lacking volume & ep query parameters, no chronological series search possible: {0}", Definition.Name);
                }

                return pageableRequests;
            }

            if (!SupportsComicTextSearches && !SupportsComicIdSearches)
            {
                _logger.Debug("Indexer capabilities lacking q, title, gutterid, malid, anilistid, mangaupdatesid parameters, no chronological series search possible: {0}", Definition.Name);

                return pageableRequests;
            }

            AddComicIdPageableRequests(pageableRequests,
                categories,
                searchCriteria,
                $"&volume={searchCriteria.ReleaseDate:yyyy}&ch={searchCriteria.ReleaseDate:MM}/{searchCriteria.ReleaseDate:dd}");

            pageableRequests.AddTier();

            AddTitlePageableRequests(pageableRequests,
                categories,
                searchCriteria,
                $"&volume={searchCriteria.ReleaseDate:yyyy}&ch={searchCriteria.ReleaseDate:MM}/{searchCriteria.ReleaseDate:dd}");

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(ChronologicalVolumeSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();
            var categories = GetSearchCategories(searchCriteria);

            if (!SupportsChapterSearch)
            {
                if (SupportsSearch)
                {
                    AddTextRequests(pageableRequests, categories, GetQueryTitles(searchCriteria), [searchCriteria.Year.ToString(CultureInfo.InvariantCulture)]);
                }
                else
                {
                    _logger.Debug("Indexer capabilities lacking volume query parameter, no chronological series search possible: {0}", Definition.Name);
                }

                return pageableRequests;
            }

            if (!SupportsComicTextSearches && !SupportsComicIdSearches)
            {
                _logger.Debug("Indexer capabilities lacking q, title, gutterid, malid, anilistid, mangaupdatesid parameters, no chronological series search possible: {0}", Definition.Name);

                return pageableRequests;
            }

            AddComicIdPageableRequests(pageableRequests,
                categories,
                searchCriteria,
                $"&volume={searchCriteria.Year}");

            pageableRequests.AddTier();

            AddTitlePageableRequests(pageableRequests,
                categories,
                searchCriteria,
                $"&volume={searchCriteria.Year}");

            return pageableRequests;
        }
    }
}
