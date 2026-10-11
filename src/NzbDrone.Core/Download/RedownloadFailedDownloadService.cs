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

            if (message.ChapterIds.Count == 1)
            {
                _logger.Debug("Failed download only contains one chapter, searching again");

                _commandQueueManager.Push(new ChapterSearchCommand(message.ChapterIds));

                return;
            }

            var volumeNumber = _workService.GetWork(message.ChapterIds.First()).VolumeNumber;
            var chaptersInVolume = volumeNumber.HasValue ? _workService.GetWorksByVolume(message.SeriesId, volumeNumber.Value).Where(w => w.Kind == WorkKind.Chapter && w.InEdition).ToList() : new List<Work>();

            if (volumeNumber.HasValue && message.ChapterIds.Count == chaptersInVolume.Count)
            {
                _logger.Debug("Failed download was entire volume, searching again");

                _commandQueueManager.Push(new VolumeSearchCommand
                {
                    SeriesId = message.SeriesId,
                    VolumeNumber = volumeNumber.Value
                });

                return;
            }

            _logger.Debug("Failed download contains multiple chapters, probably a double chapter, searching again");

            _commandQueueManager.Push(new ChapterSearchCommand(message.ChapterIds));
        }
    }
}
