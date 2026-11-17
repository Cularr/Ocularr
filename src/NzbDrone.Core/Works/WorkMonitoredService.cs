using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Works
{
    public interface IWorkMonitoredService
    {
        void SetWorkMonitoredStatus(Series series, MonitoringOptions monitoringOptions);
    }

    public class WorkMonitoredService : IWorkMonitoredService
    {
        private readonly ISeriesService _seriesService;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public WorkMonitoredService(ISeriesService seriesService, IWorkService workService, Logger logger)
        {
            _seriesService = seriesService;
            _workService = workService;
            _logger = logger;
        }

        public void SetWorkMonitoredStatus(Series series, MonitoringOptions monitoringOptions)
        {
            if (monitoringOptions == null)
            {
                _seriesService.UpdateSeries(series, false);
                return;
            }

            if (monitoringOptions.Monitor == MonitorTypes.Skip)
            {
                return;
            }

            var seriesWorks = _workService.GetSeriesWorks(series.Id);
            var works = seriesWorks.Works;

            _logger.Debug("[{0}] Setting work monitored status to {1}", series.Title, monitoringOptions.Monitor);

            if (monitoringOptions.Monitor == MonitorTypes.Unknown)
            {
                SetLegacyMonitoredStatus(works, monitoringOptions);
            }
            else
            {
                var monitored = GetMonitoredWorks(seriesWorks, monitoringOptions.Monitor);

                foreach (var work in works)
                {
                    work.Monitored = monitored.Contains(work);
                }
            }

            _workService.SetMonitored(series.Id, works.Where(w => w.Monitored).Select(w => w.Id), true);
            _workService.SetMonitored(series.Id, works.Where(w => !w.Monitored).Select(w => w.Id), false);
            _seriesService.UpdateSeries(series, false);
        }

        private static HashSet<Work> GetMonitoredWorks(SeriesWorks seriesWorks, MonitorTypes monitor)
        {
            var works = seriesWorks.Works;
            var regular = works.Where(w => w.InEdition && w.CountType != WorkCountType.Extra).ToList();
            var volumes = regular.Where(w => w.Kind == WorkKind.Volume && w.Number.HasValue).OrderBy(w => w.Number).ToList();

            IEnumerable<Work> WithChildren(Work parent)
            {
                if (parent == null)
                {
                    return Array.Empty<Work>();
                }

                var ids = seriesWorks.GetCoveredIds(new[] { parent });

                return works.Where(w => ids.Contains(w.Id) && (w.Id == parent.Id || w.CountType != WorkCountType.Extra));
            }

            switch (monitor)
            {
                case MonitorTypes.All:
                    return regular.ToHashSet();
                case MonitorTypes.None:
                    return new HashSet<Work>();
                case MonitorTypes.Future:
                    return regular.Where(w => !w.ReleaseDateUtc.HasValue || w.ReleaseDateUtc.Value >= DateTime.UtcNow).ToHashSet();
                case MonitorTypes.Missing:
                    return regular.Where(w => !w.HasFile).ToHashSet();
                case MonitorTypes.Existing:
                    return regular.Where(w => w.HasFile).ToHashSet();
                case MonitorTypes.Recent:
                    return regular.Where(w => !w.ReleaseDateUtc.HasValue || w.ReleaseDateUtc.Value >= DateTime.UtcNow.AddDays(-90)).ToHashSet();
                case MonitorTypes.Pilot:
                    return WithChildren(regular.Where(w => w.Kind is WorkKind.Chapter or WorkKind.Magazine && w.Number.HasValue).OrderBy(w => w.Number).FirstOrDefault()).ToHashSet();
                case MonitorTypes.FirstVolume:
                    return WithChildren(volumes.FirstOrDefault()).ToHashSet();
#pragma warning disable CS0612
                case MonitorTypes.LastVolume:
                case MonitorTypes.LatestVolume:
#pragma warning restore CS0612
                    return WithChildren(volumes.LastOrDefault()).ToHashSet();
                case MonitorTypes.MonitorSpecials:
                    return works.Where(w => w.Monitored || (w.InEdition && w.CountType == WorkCountType.Extra)).ToHashSet();
                case MonitorTypes.UnmonitorSpecials:
                    return works.Where(w => w.Monitored && (!w.InEdition || w.CountType != WorkCountType.Extra)).ToHashSet();
                default:
                    return works.Where(w => w.Monitored).ToHashSet();
            }
        }

        private static void SetLegacyMonitoredStatus(List<Work> works, MonitoringOptions monitoringOptions)
        {
            foreach (var work in works.Where(w => w.InEdition && w.HasFile))
            {
                work.Monitored = !monitoringOptions.IgnoreChaptersWithFiles;
            }

            foreach (var work in works.Where(w => w.InEdition && !w.HasFile && w.ReleaseDateUtc.HasValue && w.ReleaseDateUtc.Value.Before(DateTime.UtcNow)))
            {
                work.Monitored = !monitoringOptions.IgnoreChaptersWithoutFiles;
            }
        }
    }
}
