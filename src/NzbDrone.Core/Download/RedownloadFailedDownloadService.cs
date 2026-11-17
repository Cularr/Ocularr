using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Messaging;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Download
{
    public class RedownloadFailedDownloadService : IHandle<DownloadFailedEvent>
    {
        private readonly IConfigService _configService;
        private readonly IWorkService _workService;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly Logger _logger;

        public RedownloadFailedDownloadService(IConfigService configService,
                                               IWorkService workService,
                                               IManageCommandQueue commandQueueManager,
                                               Logger logger)
        {
            _configService = configService;
            _workService = workService;
            _commandQueueManager = commandQueueManager;
            _logger = logger;
        }

        [EventHandleOrder(EventHandleOrder.Last)]
        public void Handle(DownloadFailedEvent message)
        {
            if (message.SkipRedownload)
            {
                _logger.Debug("Skip redownloading requested by user");
                return;
            }

            if (!_configService.AutoRedownloadFailed)
            {
                _logger.Debug("Auto redownloading failed chapters is disabled");
                return;
            }

            if (message.ReleaseSource == ReleaseSourceType.InteractiveSearch && !_configService.AutoRedownloadFailedFromInteractiveSearch)
            {
                _logger.Debug("Auto redownloading failed chapters from interactive search is disabled");
                return;
            }

            if (message.WorkIds.Count == 1)
            {
                _logger.Debug("Failed download only contains one chapter, searching again");

                _commandQueueManager.Push(new ChapterSearchCommand(message.WorkIds) { SeriesId = message.SeriesId });

                return;
            }

            var seriesWorks = _workService.GetSeriesWorks(message.SeriesId);
            var failedWorks = message.WorkIds.Select(id => seriesWorks.Works.SingleOrDefault(w => w.Id == id)).Where(w => w != null);
            var remainingWorkIds = new List<int>();

            foreach (var group in failedWorks.GroupBy(seriesWorks.GetEditionVolume))
            {
                var volume = group.Key;
                var chaptersInVolume = volume != null ? seriesWorks.GetEditionChapters(volume) : new List<Work>();

                if (volume != null && (group.Contains(volume) || (chaptersInVolume.Any() && chaptersInVolume.All(group.Contains))))
                {
                    _logger.Debug("Failed download contains entire volume {0}, searching again", volume);

                    _commandQueueManager.Push(new VolumeSearchCommand
                    {
                        SeriesId = message.SeriesId,
                        VolumeWorkId = volume.Id
                    });

                    continue;
                }

                remainingWorkIds.AddRange(group.Select(w => w.Id));
            }

            if (remainingWorkIds.Any())
            {
                _logger.Debug("Failed download contains multiple chapters, probably a double chapter, searching again");

                _commandQueueManager.Push(new ChapterSearchCommand(remainingWorkIds) { SeriesId = message.SeriesId });
            }
        }
    }
}
