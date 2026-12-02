using System.Collections.Generic;
using System.Threading.Tasks;
using NzbDrone.Common.Http;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.ThingiProvider;

namespace NzbDrone.Core.Indexers
{
    public interface IIndexer : IProvider
    {
        bool SupportsRss { get; }
        bool SupportsSearch { get; }
        DownloadProtocol Protocol { get; }
        IEnumerable<FailDownloads> DefaultFailDownloads { get; }

        Task<IList<ReleaseInfo>> FetchRecent();
        Task<IList<ReleaseInfo>> Fetch(VolumeSearchCriteria searchCriteria);
        Task<IList<ReleaseInfo>> Fetch(SingleChapterSearchCriteria searchCriteria);
        Task<IList<ReleaseInfo>> Fetch(ChronologicalChapterSearchCriteria searchCriteria);
        Task<IList<ReleaseInfo>> Fetch(ChronologicalVolumeSearchCriteria searchCriteria);
        Task<IList<ReleaseInfo>> Fetch(SequentialChapterSearchCriteria searchCriteria);
        Task<IList<ReleaseInfo>> Fetch(SequentialVolumeSearchCriteria searchCriteria);
        Task<IList<ReleaseInfo>> Fetch(SpecialChapterSearchCriteria searchCriteria);
        HttpRequest GetDownloadRequest(string link);
    }
}
