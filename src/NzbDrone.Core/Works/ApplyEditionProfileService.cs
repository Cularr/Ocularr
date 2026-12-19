using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Commands;
using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.Works
{
    public interface IApplyEditionProfileService
    {
        void Apply(Series series);
        void SelectEdition(Series series);
        void SelectManualIfEditionNotInProfile(Series series);
        void SwitchToManualIfEditionsDiffer(Series series);
    }

    public class ApplyEditionProfileService : IApplyEditionProfileService, IExecute<ApplyEditionProfileCommand>
    {
        private readonly ISeriesService _seriesService;
        private readonly IEditionSelectionService _editionSelectionService;
        private readonly IEditionMonitoredService _editionMonitoredService;
        private readonly IWorkCollectionRepository _collectionRepository;
        private readonly Logger _logger;

        public ApplyEditionProfileService(ISeriesService seriesService,
                                          IEditionSelectionService editionSelectionService,
                                          IEditionMonitoredService editionMonitoredService,
                                          IWorkCollectionRepository collectionRepository,
                                          Logger logger)
        {
            _seriesService = seriesService;
            _editionSelectionService = editionSelectionService;
            _editionMonitoredService = editionMonitoredService;
            _collectionRepository = collectionRepository;
            _logger = logger;
        }

        public void Apply(Series series)
        {
            if (series.EditionProfileId == 0)
            {
                return;
            }

            var editions = _editionSelectionService.SelectByProfile(series);

            if (editions.Empty())
            {
                return;
            }

            _editionMonitoredService.MonitorOnly(series, editions.Select(c => c.Id).ToList());

            var selected = editions[0];

            if (series.SelectedCollectionId == selected.Id)
            {
                return;
            }

            _logger.Debug("[{0}] Selecting edition {1} of edition profile", series.Title, selected.Id);

            series.SelectedCollectionId = selected.Id;
            _seriesService.UpdateSeries(series);
        }

        public void SelectEdition(Series series)
        {
            if (series.EditionProfileId == 0)
            {
                return;
            }

            series.SelectedCollectionId = _editionSelectionService.SelectByProfile(series).FirstOrDefault()?.Id ?? series.SelectedCollectionId;
        }

        public void SelectManualIfEditionNotInProfile(Series series)
        {
            if (series.EditionProfileId != 0 && _editionSelectionService.SelectByProfile(series).All(c => c.Id != series.SelectedCollectionId))
            {
                series.EditionProfileId = 0;
            }
        }

        public void SwitchToManualIfEditionsDiffer(Series series)
        {
            if (series.EditionProfileId == 0 || MatchesProfile(series))
            {
                return;
            }

            _logger.Debug("[{0}] Editions no longer match the edition profile, switching to manual", series.Title);

            series.EditionProfileId = 0;
            _seriesService.UpdateSeries(series);
        }

        public void Execute(ApplyEditionProfileCommand message)
        {
            var seriesIds = _seriesService.GetAllSeries().Where(s => s.EditionProfileId == message.EditionProfileId).Select(s => s.Id).ToList();

            foreach (var seriesId in seriesIds)
            {
                var series = _seriesService.GetSeries(seriesId);

                if (series.EditionProfileId == message.EditionProfileId)
                {
                    Apply(series);
                }
            }
        }

        private bool MatchesProfile(Series series)
        {
            var profileEditionIds = _editionSelectionService.SelectByProfile(series).Select(c => c.Id).ToHashSet();

            if (!series.SelectedCollectionId.HasValue || !profileEditionIds.Remove(series.SelectedCollectionId.Value))
            {
                return false;
            }

            var monitoredEditionIds = _collectionRepository.GetBySeriesId(series.Id).Where(c => c.Monitored).Select(c => c.Id).ToList();

            return monitoredEditionIds.Empty() || profileEditionIds.SetEquals(monitoredEditionIds.Where(id => id != series.SelectedCollectionId));
        }
    }
}
