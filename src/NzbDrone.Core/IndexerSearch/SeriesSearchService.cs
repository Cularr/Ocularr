using System;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.IndexerSearch
{
    public class SeriesSearchService : IExecute<SeriesSearchCommand>
    {
        private readonly ISeriesService _seriesService;
        private readonly IChapterService _chapterService;
        private readonly ISearchForReleases _releaseSearchService;
        private readonly IProcessDownloadDecisions _processDownloadDecisions;
        private readonly Logger _logger;

        public SeriesSearchService(ISeriesService seriesService,
                                   IChapterService chapterService,
                                   ISearchForReleases releaseSearchService,
                                   IProcessDownloadDecisions processDownloadDecisions,
                                   Logger logger)
        {
            _seriesService = seriesService;
            _chapterService = chapterService;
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

            if (series.Volumes.None(s => s.Monitored))
            {
                _logger.Debug("No volumes of {0} are monitored, searching for all monitored chapters", series.Title);

                var chapters = _chapterService.GetChapterBySeries(series.Id)
                    .Where(e => e.Monitored &&
                                !e.HasFile &&
                                e.ReleaseDateUtc.HasValue &&
                                e.ReleaseDateUtc.Value.Before(DateTime.UtcNow))
                    .ToList();

                foreach (var chapter in chapters)
                {
                    var decisions = _releaseSearchService.ChapterSearch(chapter, userInvokedSearch, false).GetAwaiter().GetResult();
                    var processDecisions = _processDownloadDecisions.ProcessDecisions(decisions).GetAwaiter().GetResult();
                    downloadedCount += processDecisions.Grabbed.Count;
                }
            }
            else
            {
                foreach (var volume in series.Volumes.OrderBy(s => s.VolumeNumber))
                {
                    if (!volume.Monitored)
                    {
                        _logger.Debug("Volume {0} of {1} is not monitored, skipping search", volume.VolumeNumber, series.Title);
                        continue;
                    }

                    var decisions = _releaseSearchService.VolumeSearch(message.SeriesId, volume.VolumeNumber, !profile.UpgradeAllowed, true, userInvokedSearch, false).GetAwaiter().GetResult();
                    var processDecisions = _processDownloadDecisions.ProcessDecisions(decisions).GetAwaiter().GetResult();
                    downloadedCount += processDecisions.Grabbed.Count;
                }
            }

            _logger.ProgressInfo("Series search completed. {0} reports downloaded.", downloadedCount);
        }
    }
}
