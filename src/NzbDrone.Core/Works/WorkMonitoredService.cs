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
                _seriesService.UpdateSeries(series);
                return;
            }

            if (monitoringOptions.Monitor == MonitorTypes.Skip)
            {
                return;
            }

            var seriesWorks = _workService.GetSeriesWorks(series.Id);
            var works = seriesWorks.Works;

            _logger.Debug("[{0}] Setting work monitored status to {1}", series.Title, monitoringOptions.Monitor);

            var editions = GetEditions(seriesWorks, series.SelectedCollectionId);
            var editionWorks = editions.SelectMany(e => e).ToHashSet();

            if (monitoringOptions.Monitor == MonitorTypes.Unknown)
            {
                SetLegacyMonitoredStatus(works, editionWorks, monitoringOptions);
            }
            else
            {
                var monitored = GetMonitoredWorks(seriesWorks, editions, editionWorks, monitoringOptions.Monitor);

                foreach (var work in editionWorks)
                {
                    work.Monitored = monitored.Contains(work);
                }
            }

            if (monitoringOptions is AddSeriesOptions)
            {
                foreach (var work in works.Where(w => !editionWorks.Contains(w)))
                {
                    work.Monitored = false;
                }
            }

            _workService.SetMonitored(series.Id, works.Where(w => w.Monitored).Select(w => w.Id), true);
            _workService.SetMonitored(series.Id, works.Where(w => !w.Monitored).Select(w => w.Id), false);
            _seriesService.UpdateSeries(series);
        }

        private static bool IsRegular(Work work) => work.CountType != WorkCountType.Extra;

        private static List<HashSet<Work>> GetEditions(SeriesWorks seriesWorks, int? selectedCollectionId)
        {
            var chapterMemberIds = seriesWorks.Collections.Where(c => c.Kind == WorkKind.Chapter).SelectMany(c => seriesWorks.GetMemberIds(c.Id)).ToHashSet();
            var chapterIds = seriesWorks.GetCoveredIds(seriesWorks.Works.Where(w => chapterMemberIds.Contains(w.Id)));
            var editions = new List<HashSet<Work>> { seriesWorks.Works.Where(w => w.InEdition || chapterIds.Contains(w.Id)).ToHashSet() };

            foreach (var collectionId in seriesWorks.Members.Select(m => m.CollectionId).Where(id => id != selectedCollectionId).Distinct())
            {
                var editionIds = seriesWorks.GetEditionIds(collectionId);

                editions.Add(seriesWorks.Works.Where(w => editionIds.Contains(w.Id) && !w.InEdition && w.Kind is WorkKind.Volume or WorkKind.Magazine).ToHashSet());
            }

            return editions;
        }

        private static HashSet<Work> GetMonitoredWorks(SeriesWorks seriesWorks, List<HashSet<Work>> editions, HashSet<Work> editionWorks, MonitorTypes monitor)
        {
            switch (monitor)
            {
                case MonitorTypes.MonitorSpecials:
                    return editionWorks.Where(w => w.Monitored || w.CountType == WorkCountType.Extra).ToHashSet();
                case MonitorTypes.UnmonitorSpecials:
                    return editionWorks.Where(w => w.Monitored && w.CountType != WorkCountType.Extra).ToHashSet();
                default:
                    return editions.SelectMany(e => GetMonitoredEditionWorks(seriesWorks, e, monitor).Where(e.Contains)).ToHashSet();
            }
        }

        private static HashSet<Work> GetMonitoredEditionWorks(SeriesWorks seriesWorks, HashSet<Work> edition, MonitorTypes monitor)
        {
            var works = seriesWorks.Works;
            var regular = edition.Where(IsRegular).ToList();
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
                    return WithChildren(regular.Where(w => w.Kind is WorkKind.Chapter or WorkKind.Magazine && w.Number.HasValue).OrderBy(w => w.Kind != WorkKind.Magazine).ThenBy(w => w.Kind == WorkKind.Magazine ? w.VolumeNumber : 0).ThenBy(w => w.Number).FirstOrDefault()).ToHashSet();
                case MonitorTypes.FirstVolume:
                    return WithChildren(volumes.FirstOrDefault()).ToHashSet();
#pragma warning disable CS0612
                case MonitorTypes.LastVolume:
                case MonitorTypes.LatestVolume:
#pragma warning restore CS0612
                    return WithChildren(volumes.LastOrDefault()).ToHashSet();
                default:
                    return edition.Where(w => w.Monitored).ToHashSet();
            }
        }

        private static void SetLegacyMonitoredStatus(List<Work> works, HashSet<Work> editionWorks, MonitoringOptions monitoringOptions)
        {
            foreach (var work in works.Where(w => editionWorks.Contains(w) && w.HasFile))
            {
                work.Monitored = !monitoringOptions.IgnoreChaptersWithFiles;
            }

            foreach (var work in works.Where(w => editionWorks.Contains(w) && !w.HasFile && w.ReleaseDateUtc.HasValue && w.ReleaseDateUtc.Value.Before(DateTime.UtcNow)))
            {
                work.Monitored = !monitoringOptions.IgnoreChaptersWithoutFiles;
            }
        }
    }
}
