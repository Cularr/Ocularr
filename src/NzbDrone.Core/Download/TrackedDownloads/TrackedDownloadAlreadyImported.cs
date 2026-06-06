using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.History;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Download.TrackedDownloads
{
    public interface ITrackedDownloadAlreadyImported
    {
        bool IsImported(TrackedDownload trackedDownload, List<ChapterHistory> historyItems);
    }

    public class TrackedDownloadAlreadyImported : ITrackedDownloadAlreadyImported
    {
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public TrackedDownloadAlreadyImported(IWorkService workService, Logger logger)
        {
            _workService = workService;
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

            var importedIds = historyItems.GroupBy(h => h.WorkId)
                                          .Where(g => g.First().EventType == ChapterHistoryEventType.DownloadFolderImported)
                                          .Select(g => g.Key)
                                          .ToHashSet();

            if (importedIds.Empty())
            {
                _logger.Trace("No imported history for {0}", trackedDownload.DownloadItem.Title);
                return false;
            }

            var expectedWorks = trackedDownload.RemoteWork.Works;
            var seriesWorks = expectedWorks.Any() ? _workService.GetSeriesWorks(expectedWorks.First().SeriesId) : new SeriesWorks();
            importedIds.UnionWith(seriesWorks.GetCoveredIds(seriesWorks.Works.Where(w => importedIds.Contains(w.Id))));
            var allChaptersImportedInHistory = expectedWorks.All(w => seriesWorks.Covers(importedIds, w));

            _logger.Trace("All chapters for '{0}' have been imported: {1}", trackedDownload.DownloadItem.Title, allChaptersImportedInHistory);

            return allChaptersImportedInHistory;
        }
    }
}
