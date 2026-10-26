using System.Collections.Generic;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.IndexerSearch
{
    public class TitleSearchResult
    {
        public List<ReleaseInfo> Releases { get; }
        public HashSet<int> CompleteIndexerIds { get; }

        public TitleSearchResult(List<ReleaseInfo> releases, HashSet<int> completeIndexerIds)
        {
            Releases = releases;
            CompleteIndexerIds = completeIndexerIds;
        }
    }
}
