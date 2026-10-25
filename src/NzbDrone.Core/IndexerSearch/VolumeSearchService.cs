using System.Linq;
using NLog;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.IndexerSearch
{
    public class VolumeSearchService : IExecute<VolumeSearchCommand>
    {
        private readonly ISearchForReleases _releaseSearchService;
        private readonly IProcessDownloadDecisions _processDownloadDecisions;
        private readonly ISeriesService _seriesService;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public VolumeSearchService(ISearchForReleases releaseSearchService,
                                   IProcessDownloadDecisions processDownloadDecisions,
                                   ISeriesService seriesService,
                                   IWorkService workService,
                                   Logger logger)
        {
            _releaseSearchService = releaseSearchService;
            _processDownloadDecisions = processDownloadDecisions;
            _seriesService = seriesService;
            _workService = workService;
            _logger = logger;
        }

        public void Execute(VolumeSearchCommand message)
        {
            var series = _seriesService.GetSeries(message.SeriesId);
            var seriesWorks = _workService.GetSeriesWorks(series.Id);
            var volume = seriesWorks.Works
                .Where(w => w.Kind == WorkKind.Volume && w.MatchesNumber(message.VolumeNumber))
                .OrderBy(w => series.SelectedCollectionId.HasValue && seriesWorks.GetCollections(w).Any(c => c.Id == series.SelectedCollectionId.Value) ? 0 : 1)
                .ThenBy(w => w.Id)
                .FirstOrDefault();

            if (volume == null)
            {
                _logger.ProgressInfo("No volume {0} found for {1}", message.VolumeNumber, series.Title);
                return;
            }

            var decisions = _releaseSearchService.VolumeSearch(volume.Id, false, true, message.Trigger == CommandTrigger.Manual, false).GetAwaiter().GetResult();
            var processed = _processDownloadDecisions.ProcessDecisions(decisions).GetAwaiter().GetResult();

            _logger.ProgressInfo("Volume search completed. {0} reports downloaded.", processed.Grabbed.Count);
        }
    }
}
