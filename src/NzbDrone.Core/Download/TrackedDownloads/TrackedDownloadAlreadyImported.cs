using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.History;

namespace NzbDrone.Core.Download.TrackedDownloads
{
    public interface ITrackedDownloadAlreadyImported
    {
        bool IsImported(TrackedDownload trackedDownload, List<ChapterHistory> historyItems);
    }

    public class TrackedDownloadAlreadyImported : ITrackedDownloadAlreadyImported
    {
        private readonly Logger _logger;

        public TrackedDownloadAlreadyImported(Logger logger)
        {
            _logger = logger;
        }

        public bool IsImported(TrackedDownload trackedDownload, List<ChapterHistory> historyItems)
        {
            _logger.Trace("Checking if all chapters for '{0}' have been imported", trackedDownload.DownloadItem.Title);

            if (historyItems.Empty())
            {
                _logger.Trace("No history for {0}", trackedDownload.DownloadItem.Title);
                return false;
            }

            var allChaptersImportedInHistory = trackedDownload.RemoteChapter.Chapters.All(e =>
            {
                var lastHistoryItem = historyItems.FirstOrDefault(h => h.ChapterId == e.Id);

                if (lastHistoryItem == null)
                {
                    _logger.Trace("No history for chapter: S{0:00}E{1:00} [{2}]", e.VolumeNumber, e.ChapterNumber, e.Id);
                    return false;
                }

                _logger.Trace("Last event for chapter: S{0:00}E{1:00} [{2}] is: {3}", e.VolumeNumber, e.ChapterNumber, e.Id, lastHistoryItem.EventType);

                return lastHistoryItem.EventType == ChapterHistoryEventType.DownloadFolderImported;
            });

            _logger.Trace("All chapters for '{0}' have been imported: {1}", trackedDownload.DownloadItem.Title, allChaptersImportedInHistory);

            return allChaptersImportedInHistory;
        }
    }
}
