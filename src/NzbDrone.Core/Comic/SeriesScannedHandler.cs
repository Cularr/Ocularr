using NLog;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Comic
{
    public class SeriesScannedHandler : IHandle<SeriesScannedEvent>,
                                        IHandle<SeriesScanSkippedEvent>
    {
        private readonly IWorkMonitoredService _workMonitoredService;
        private readonly ISeriesService _seriesService;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IWorkRefreshedService _workRefreshedService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IUnsortedFolderScanner _unsortedFolderScanner;
        private readonly IRootFolderService _rootFolderService;
        private readonly IConfigService _configService;
        private readonly IEditionSelectionService _editionSelectionService;
        private readonly IEditionMonitoredService _editionMonitoredService;

        private readonly Logger _logger;

        public SeriesScannedHandler(IWorkMonitoredService workMonitoredService,
                                    ISeriesService seriesService,
                                    IManageCommandQueue commandQueueManager,
                                    IWorkRefreshedService workRefreshedService,
                                    IEventAggregator eventAggregator,
                                    IUnsortedFolderScanner unsortedFolderScanner,
                                    IRootFolderService rootFolderService,
                                    IConfigService configService,
                                    IEditionSelectionService editionSelectionService,
                                    IEditionMonitoredService editionMonitoredService,
                                    Logger logger)
        {
            _workMonitoredService = workMonitoredService;
            _seriesService = seriesService;
            _commandQueueManager = commandQueueManager;
            _workRefreshedService = workRefreshedService;
            _eventAggregator = eventAggregator;
            _unsortedFolderScanner = unsortedFolderScanner;
            _rootFolderService = rootFolderService;
            _configService = configService;
            _editionSelectionService = editionSelectionService;
            _editionMonitoredService = editionMonitoredService;
            _logger = logger;
        }

        private void HandleScanEvents(Series series)
        {
            var addOptions = series.AddOptions;

            if (addOptions == null)
            {
                _workRefreshedService.Search(series);
                return;
            }

            if (!series.SelectedCollectionId.HasValue)
            {
                _logger.Debug("[{0}] has no edition yet, keeping post-add actions", series.Title);
                return;
            }

            _logger.Info("[{0}] was recently added, performing post-add actions", series.Title);

            if (addOptions.UnsortedFiles?.Count > 0)
            {
                _unsortedFolderScanner.ImportFiles(series, _rootFolderService.GetBestRootFolderPath(series.Path), addOptions.UnsortedFiles);
            }

            if (_configService.EditionImportMode == EditionImportMode.MatchingEdition)
            {
                _editionSelectionService.SelectFromFiles(series);

                if (addOptions.MonitorsOnAdd())
                {
                    _editionMonitoredService.MonitorEditionsWithFiles(series);
                }
            }

            _workMonitoredService.SetWorkMonitoredStatus(series, addOptions);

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

            _eventAggregator.PublishEvent(new SeriesAddCompletedEvent(series));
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
