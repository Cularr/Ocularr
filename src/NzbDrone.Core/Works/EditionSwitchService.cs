using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Works
{
    public interface IEditionSwitchService
    {
        void Apply(Series series, Series storedSeries);
        void Apply(List<Series> series);
    }

    public class EditionSwitchService : IEditionSwitchService
    {
        private readonly IWorkCollectionRepository _collectionRepository;
        private readonly IWorkLayoutService _layoutService;
        private readonly ISeriesRepository _seriesRepository;
        private readonly IWorkFileStateService _fileStateService;

        public EditionSwitchService(IWorkCollectionRepository collectionRepository, IWorkLayoutService layoutService, ISeriesRepository seriesRepository, IWorkFileStateService fileStateService)
        {
            _collectionRepository = collectionRepository;
            _layoutService = layoutService;
            _seriesRepository = seriesRepository;
            _fileStateService = fileStateService;
        }

        public void Apply(Series series, Series storedSeries)
        {
            if (!series.SelectedCollectionId.HasValue || series.SelectedCollectionId == storedSeries.SelectedCollectionId)
            {
                return;
            }

            var collections = _collectionRepository.GetBySeriesId(series.Id);
            var selected = collections.FirstOrDefault(c => c.Id == series.SelectedCollectionId);

            if (selected == null)
            {
                return;
            }

            series.Ordering = DefaultCollectionSelector.OrderingFor(selected.Kind);
            MoveToggle(series.Id, collections, collections.FirstOrDefault(c => c.Id == storedSeries.SelectedCollectionId), selected);
            series.SelectedCollection = selected;
            _layoutService.Recalculate(series);
        }

        public void Apply(List<Series> series)
        {
            var storedSeries = _seriesRepository.Get(series.Select(s => s.Id)).ToDictionary(s => s.Id);

            series.ForEach(s => Apply(s, storedSeries[s.Id]));
        }

        private void MoveToggle(int seriesId, List<WorkCollection> collections, WorkCollection previous, WorkCollection selected)
        {
            if (previous is not { Monitored: true } || collections.Any(c => c.Monitored && c.Id != previous.Id))
            {
                return;
            }

            previous.Monitored = false;
            selected.Monitored = true;

            _collectionRepository.SetFields(new List<WorkCollection> { previous, selected }, c => c.Monitored);
            _fileStateService.Recalculate(seriesId);
        }
    }
}
