using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    public class AggregateReleaseInfo : IAggregateLocalChapter
    {
        public int Order => 1;

        private readonly IHistoryService _historyService;

        public AggregateReleaseInfo(IHistoryService historyService)
        {
            _historyService = historyService;
        }

        public LocalChapter Aggregate(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            if (downloadClientItem == null)
            {
                return localChapter;
            }

            var grabbedHistories = _historyService.FindByDownloadId(downloadClientItem.DownloadId)
                .Where(h => h.EventType == ChapterHistoryEventType.Grabbed)
                .ToList();

            if (grabbedHistories.Empty())
            {
                return localChapter;
            }

            localChapter.Release = new GrabbedReleaseInfo(grabbedHistories);

            return localChapter;
        }
    }
}
