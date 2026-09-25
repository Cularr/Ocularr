using NLog;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Comic
{
    public class SeriesScannedHandler : IHandle<SeriesScannedEvent>,
                                        IHandle<SeriesScanSkippedEvent>
    {
        private readonly IChapterMonitoredService _chapterMonitoredService;
        private readonly ISeriesService _seriesService;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IChapterRefreshedService _chapterRefreshedService;
        private readonly IEventAggregator _eventAggregator;

        private readonly Logger _logger;

        public SeriesScannedHandler(IChapterMonitoredService chapterMonitoredService,
                                    ISeriesService seriesService,
                                    IManageCommandQueue commandQueueManager,
                                    IChapterRefreshedService chapterRefreshedService,
                                    IEventAggregator eventAggregator,
                                    Logger logger)
        {
            _chapterMonitoredService = chapterMonitoredService;
            _seriesService = seriesService;
            _commandQueueManager = commandQueueManager;
            _chapterRefreshedService = chapterRefreshedService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        private void HandleScanEvents(Series series)
        {
            var addOptions = series.AddOptions;

            if (addOptions == null)
            {
                _chapterRefreshedService.Search(series);
                return;
            }

            _logger.Info("[{0}] was recently added, performing post-add actions", series.Title);
            _chapterMonitoredService.SetChapterMonitoredStatus(series, addOptions);

            _eventAggregator.PublishEvent(new SeriesAddCompletedEvent(series));

            // If both options are enabled search for the whole series, which will only include monitored chapters.
            // This way multiple searches for the same volume are skipped, though a volume that can't be upgraded may be
            // searched, but the logs will be more explicit.

            if (addOptions.SearchForMissingChapters && addOptions.SearchForCutoffUnmetChapters)
            {
                _commandQueueManager.Push(new SeriesSearchCommand(series.Id));
            }
            else
            {
                if (addOptions.SearchForMissingChapters)
                {
                    _commandQueueManager.Push(new MissingChapterSearchCommand(series.Id));
                }

                if (addOptions.SearchForCutoffUnmetChapters)
                {
                    _commandQueueManager.Push(new CutoffUnmetChapterSearchCommand(series.Id));
                }
            }

            series.AddOptions = null;
            _seriesService.RemoveAddOptions(series);
        }

        public void Handle(SeriesScannedEvent message)
        {
            HandleScanEvents(message.Series);
        }

        public void Handle(SeriesScanSkippedEvent message)
        {
            HandleScanEvents(message.Series);
        }
    }
}
