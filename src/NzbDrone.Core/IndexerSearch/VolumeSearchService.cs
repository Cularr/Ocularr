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

            if (message.VolumeWorkId == 0 && message.VolumeNumber.HasValue)
            {
                var yearDecisions = _releaseSearchService.YearSearch(series.Id, message.VolumeNumber.Value, true, message.Trigger == CommandTrigger.Manual, false).GetAwaiter().GetResult();
                var yearProcessed = _processDownloadDecisions.ProcessDecisions(yearDecisions).GetAwaiter().GetResult();

                _logger.ProgressInfo("Volume search completed. {0} reports downloaded.", yearProcessed.Grabbed.Count);
                return;
            }

            var volume = _workService.GetSeriesWorks(series.Id).Works.SingleOrDefault(w => w.Id == message.VolumeWorkId && w.Kind == WorkKind.Volume);

            if (volume == null)
            {
                _logger.ProgressInfo("No volume {0} found for {1}", message.VolumeWorkId, series.Title);
                return;
            }

            var decisions = _releaseSearchService.VolumeSearch(volume.Id, false, true, message.Trigger == CommandTrigger.Manual, false).GetAwaiter().GetResult();
            var processed = _processDownloadDecisions.ProcessDecisions(decisions).GetAwaiter().GetResult();

            _logger.ProgressInfo("Volume search completed. {0} reports downloaded.", processed.Grabbed.Count);
        }
    }
}
