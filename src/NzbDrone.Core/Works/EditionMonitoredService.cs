using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Works
{
    public interface IEditionMonitoredService
    {
        void SetEditionsMonitored(int seriesId, List<int> collectionIds, bool monitored);
        void SetSelectedEditionMonitored(Series series, bool monitored);
        bool UnmonitorHiddenEditions(Series series);
        void MonitorOnly(Series series, List<int> collectionIds);
        void MonitorEditionsWithFiles(Series series);
    }

    public class EditionMonitoredService : IEditionMonitoredService
    {
        private readonly ISeriesService _seriesService;
        private readonly IWorkCollectionRepository _collectionRepository;
        private readonly IWorkService _workService;
        private readonly IWorkLayoutService _layoutService;
        private readonly IWorkFileStateService _fileStateService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public EditionMonitoredService(ISeriesService seriesService,
                                       IWorkCollectionRepository collectionRepository,
                                       IWorkService workService,
                                       IWorkLayoutService layoutService,
                                       IWorkFileStateService fileStateService,
                                       IEventAggregator eventAggregator,
                                       Logger logger)
        {
            _seriesService = seriesService;
            _collectionRepository = collectionRepository;
            _workService = workService;
            _layoutService = layoutService;
            _fileStateService = fileStateService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void SetEditionsMonitored(int seriesId, List<int> collectionIds, bool monitored)
        {
            var series = _seriesService.GetSeries(seriesId);

            SetMonitored(series, collectionIds, monitored);
        }

        public void SetSelectedEditionMonitored(Series series, bool monitored)
        {
            if (series.SelectedCollectionId.HasValue)
            {
                SetMonitored(series, new List<int> { series.SelectedCollectionId.Value }, monitored);
            }
        }

        public bool UnmonitorHiddenEditions(Series series)
        {
            var seriesCollections = _collectionRepository.GetBySeriesId(series.Id);
            var hiddenIds = seriesCollections.Where(c => c.Id != series.SelectedCollectionId).Select(c => c.Id).ToList();

            return SetMonitored(series, seriesCollections, hiddenIds, false);
        }

        public void MonitorOnly(Series series, List<int> collectionIds)
        {
            var seriesCollections = _collectionRepository.GetBySeriesId(series.Id);

            if (seriesCollections.None(c => c.Monitored))
            {
                return;
            }

            SetMonitored(series, seriesCollections, collectionIds, true);
            SetMonitored(series, seriesCollections, seriesCollections.Select(c => c.Id).Except(collectionIds).ToList(), false);
        }

        public void MonitorEditionsWithFiles(Series series)
        {
            var withFiles = _workService.WorksWithFiles(series.Id).Where(w => w.FileState == WorkFileState.Direct).Select(w => w.Id).ToHashSet();
            var seriesWorks = _workService.GetSeriesWorks(series.Id);
            var collectionIds = seriesWorks.Collections.Where(c => seriesWorks.GetMemberIds(c.Id).Overlaps(withFiles)).Select(c => c.Id).ToList();

            SetMonitored(series, seriesWorks.Collections, collectionIds, true);
        }

        private void SetMonitored(Series series, List<int> collectionIds, bool monitored)
        {
            SetMonitored(series, _collectionRepository.GetBySeriesId(series.Id), collectionIds, monitored);
        }

        private bool SetMonitored(Series series, List<WorkCollection> seriesCollections, List<int> collectionIds, bool monitored)
        {
            var collections = seriesCollections.Where(c => collectionIds.Contains(c.Id) && c.Monitored != monitored).ToList();

            if (collections.Empty())
            {
                return false;
            }

            foreach (var collection in collections)
            {
                collection.Monitored = monitored;
            }

            _collectionRepository.SetFields(collections, c => c.Monitored);

            _logger.Debug("[{0}] Setting {1} editions monitored: {2}", series.Title, collections.Count, monitored);

            _layoutService.Recalculate(series);
            _fileStateService.Recalculate(series.Id);
            series.SelectedCollection = seriesCollections.FirstOrDefault(c => c.Id == series.SelectedCollectionId);

            if (_seriesService.UpdateAutoTaggingTags(series))
            {
                _seriesService.UpdateTags(new List<Series> { series });
            }

            _eventAggregator.PublishEvent(new SeriesWorksMonitoredChangedEvent(new List<int> { series.Id }));

            return true;
        }
    }
}
