using System.Collections.Generic;
using System.Linq;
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
            var seriesWorks = _workService.GetSeriesWorks(series.Id);
            var positions = series.SelectedCollectionId.HasValue
                ? seriesWorks.Members.Where(m => m.CollectionId == series.SelectedCollectionId.Value).ToDictionary(m => m.WorkId, m => m.Position)
                : new Dictionary<int, int>();
            var editionIds = seriesWorks.GetEditionIds(series.SelectedCollectionId);

            var ordered = seriesWorks.Works
                .GroupBy(w => w.Kind)
                .SelectMany(g => g.OrderBy(w => w.Number is null).ThenBy(w => w.Number).ThenBy(w => w.NumberLabel).ThenBy(w => w.Id)
                                  .Select((w, i) => new WorkPosition(w, i + 1)))
                .ToList();

            var changed = ordered.Where(o =>
            {
                var volumeNumber = (int?)seriesWorks.GetVolumeNumber(o.Work, series.SelectedCollectionId);
                var absoluteNumber = positions.TryGetValue(o.Work.Id, out var position) ? position : o.Position;
                var inEdition = editionIds.Contains(o.Work.Id);

                if (o.Work.VolumeNumber == volumeNumber && o.Work.AbsoluteNumber == absoluteNumber && o.Work.InEdition == inEdition)
                {
                    return false;
                }

                o.Work.VolumeNumber = volumeNumber;
                o.Work.AbsoluteNumber = absoluteNumber;
                o.Work.InEdition = inEdition;
                return true;
            }).Select(o => o.Work).ToList();

            _workService.UpdateLayout(changed);

            _logger.Debug("Updated layout of {0} works for {1}", changed.Count, series);
        }

        private sealed record WorkPosition(Work Work, int Position);
    }
}
