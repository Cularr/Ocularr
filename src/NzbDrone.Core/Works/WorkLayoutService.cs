using NLog;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Works
{
    public interface IWorkLayoutService
    {
        void Recalculate(Series series);
    }

    public class WorkLayoutService : IWorkLayoutService, IHandle<SeriesEditedEvent>
    {
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public WorkLayoutService(IWorkService workService, Logger logger)
        {
            _workService = workService;
            _logger = logger;
        }

        public void Recalculate(Series series)
        {
            Layout(series);
        }

        public void Handle(SeriesEditedEvent message)
        {
            if (message.Series.SelectedCollectionId == message.OldSeries.SelectedCollectionId)
            {
                return;
            }

            Layout(message.Series);
        }

        private void Layout(Series series)
        {
            var changed = _workService.GetSeriesWorks(series.Id).ApplyLayout(series.SelectedCollectionId);

            _workService.UpdateLayout(changed);

            _logger.Debug("Updated layout of {0} works for {1}", changed.Count, series);
        }
    }
}
