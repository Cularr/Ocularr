using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    public interface IAggregateLocalWork
    {
        int Order { get; }
        LocalWork Aggregate(LocalWork localWork, DownloadClientItem downloadClientItem);
    }
}
