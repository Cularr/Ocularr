using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Works
{
    public interface IWorkLayoutService
    {
        void Recalculate(Series series);
        void Recalculate(Series series, List<Work> added);
    }

    public class WorkLayoutService : IWorkLayoutService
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
            Recalculate(series, new List<Work>());
        }

        public void Recalculate(Series series, List<Work> added)
        {
            var seriesWorks = _workService.GetSeriesWorks(series.Id);
            var changed = seriesWorks.ApplyLayout(series.SelectedCollectionId);

            _workService.UpdateLayout(changed);

            _logger.Debug("Updated layout of {0} works for {1}", changed.Count, series);

            if (series.MonitorNewItems != NewItemMonitorTypes.InEdition || added.Empty())
            {
                return;
            }

            var outside = seriesWorks.Works.Where(w => !w.InMonitoredEdition).Select(w => w.Id).ToHashSet();
            var unwanted = added.Where(w => w.Monitored && outside.Contains(w.Id)).ToList();

            if (unwanted.Empty())
            {
                return;
            }

            foreach (var work in unwanted)
            {
                work.Monitored = false;
            }

            _workService.SetMonitored(series.Id, unwanted.Select(w => w.Id), false);
        }
    }
}
