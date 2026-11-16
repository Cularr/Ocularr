using System;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.IndexerSearch
{
    public class SeriesSearchService : IExecute<SeriesSearchCommand>
    {
        private readonly ISeriesService _seriesService;
        private readonly IWorkService _workService;
        private readonly ISearchForReleases _releaseSearchService;
        private readonly IProcessDownloadDecisions _processDownloadDecisions;
        private readonly Logger _logger;

        public SeriesSearchService(ISeriesService seriesService,
                                   IWorkService workService,
                                   ISearchForReleases releaseSearchService,
                                   IProcessDownloadDecisions processDownloadDecisions,
                                   Logger logger)
        {
            _seriesService = seriesService;
            _workService = workService;
            _releaseSearchService = releaseSearchService;
            _processDownloadDecisions = processDownloadDecisions;
            _logger = logger;
        }

        public void Execute(SeriesSearchCommand message)
        {
            var series = _seriesService.GetSeries(message.SeriesId);
            var downloadedCount = 0;
            var userInvokedSearch = message.Trigger == CommandTrigger.Manual;
            var profile = series.QualityProfile.Value;

            var seriesWorks = _workService.GetSeriesWorks(series.Id);
            var editionWorks = seriesWorks.Works.Where(w => w.InEdition).ToList();
            var monitoredVolumes = editionWorks.Where(w => w.Kind == WorkKind.Volume && w.Monitored).OrderBy(w => w.Number).ToList();
            var coveredByVolumes = monitoredVolumes.SelectMany(seriesWorks.GetChildren).Select(w => w.Id).ToHashSet();

            foreach (var volume in monitoredVolumes)
            {
                var decisions = _releaseSearchService.VolumeSearch(volume.Id, !profile.UpgradeAllowed, true, userInvokedSearch, false).GetAwaiter().GetResult();
                var processDecisions = _processDownloadDecisions.ProcessDecisions(decisions).GetAwaiter().GetResult();
                downloadedCount += processDecisions.Grabbed.Count;
            }

            var chapters = editionWorks
                .Where(w => w.Kind is not (WorkKind.Volume or WorkKind.PartialChapter) &&
                            w.Monitored &&
                            !w.HasFile &&
                            !coveredByVolumes.Contains(w.Id) &&
                            (!w.ReleaseDateUtc.HasValue || w.ReleaseDateUtc.Value.Before(DateTime.UtcNow)))
                .OrderBy(w => w.Number)
                .ToList();

            TitleSearchResult titleSearch = null;

            if (chapters.Count > 1 && series.Ordering != Order.Chronological)
            {
                titleSearch = _releaseSearchService.TitleSearch(series, chapters, userInvokedSearch).GetAwaiter().GetResult();
            }

            foreach (var chapter in chapters)
            {
                var decisions = _releaseSearchService.WorkSearch(chapter, userInvokedSearch, false, titleSearch).GetAwaiter().GetResult();
                var processDecisions = _processDownloadDecisions.ProcessDecisions(decisions).GetAwaiter().GetResult();
                downloadedCount += processDecisions.Grabbed.Count;
            }

            _logger.ProgressInfo("Series search completed. {0} reports downloaded.", downloadedCount);
        }
    }
}
