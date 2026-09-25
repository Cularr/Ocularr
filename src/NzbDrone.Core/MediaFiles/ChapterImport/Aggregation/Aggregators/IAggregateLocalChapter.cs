using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    public interface IAggregateLocalChapter
    {
        int Order { get; }
        LocalChapter Aggregate(LocalChapter localChapter, DownloadClientItem downloadClientItem);
    }
}
