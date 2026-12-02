using NzbDrone.Core.IndexerSearch.Definitions;

namespace NzbDrone.Core.Indexers
{
    public interface IIndexerRequestGenerator
    {
        IndexerPageableRequestChain GetRecentRequests();
        IndexerPageableRequestChain GetSearchRequests(SingleChapterSearchCriteria searchCriteria);
        IndexerPageableRequestChain GetSearchRequests(VolumeSearchCriteria searchCriteria);
        IndexerPageableRequestChain GetSearchRequests(ChronologicalChapterSearchCriteria searchCriteria);
        IndexerPageableRequestChain GetSearchRequests(ChronologicalVolumeSearchCriteria searchCriteria);
        IndexerPageableRequestChain GetSearchRequests(SequentialChapterSearchCriteria searchCriteria);
        IndexerPageableRequestChain GetSearchRequests(SequentialVolumeSearchCriteria searchCriteria);
        IndexerPageableRequestChain GetSearchRequests(SpecialChapterSearchCriteria searchCriteria);
    }
}
