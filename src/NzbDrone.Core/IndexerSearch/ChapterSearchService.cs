using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Queue;

namespace NzbDrone.Core.IndexerSearch
{
    public class ChapterSearchService : IExecute<ChapterSearchCommand>,
                                        IExecute<MissingChapterSearchCommand>,
                                        IExecute<CutoffUnmetChapterSearchCommand>
    {
        private readonly ISearchForReleases _releaseSearchService;
        private readonly IProcessDownloadDecisions _processDownloadDecisions;
        private readonly IChapterService _chapterService;
        private readonly IChapterCutoffService _chapterCutoffService;
        private readonly IQueueService _queueService;
        private readonly Logger _logger;

        public ChapterSearchService(ISearchForReleases releaseSearchService,
                                    IProcessDownloadDecisions processDownloadDecisions,
                                    IChapterService chapterService,
                                    IChapterCutoffService chapterCutoffService,
                                    IQueueService queueService,
                                    Logger logger)
        {
            _releaseSearchService = releaseSearchService;
            _processDownloadDecisions = processDownloadDecisions;
            _chapterService = chapterService;
            _chapterCutoffService = chapterCutoffService;
            _queueService = queueService;
            _logger = logger;
        }

        private async Task SearchForBulkChapters(List<Chapter> chapters, bool monitoredOnly, bool userInvokedSearch)
        {
            _logger.ProgressInfo("Performing search for {0} chapters", chapters.Count);
            var downloadedCount = 0;
            var groups = new List<ChapterSearchGroup>();

            foreach (var series in chapters.GroupBy(e => e.SeriesId))
            {
                foreach (var volume in series.Select(e => e).GroupBy(e => e.VolumeNumber))
                {
                    groups.Add(new ChapterSearchGroup
                    {
                        SeriesId = series.Key,
                        VolumeNumber = volume.Key,
                        Chapters = volume.ToList()
                    });
                }
            }

            foreach (var group in groups.OrderBy(g => g.Chapters.Min(e => e.LastSearchTime ?? DateTime.MinValue)))
            {
                List<DownloadDecision> decisions;

                var seriesId = group.SeriesId;
                var volumeNumber = group.VolumeNumber;
                var groupChapters = group.Chapters;

                if (groupChapters.Count > 1)
                {
                    try
                    {
                        decisions = await _releaseSearchService.VolumeSearch(seriesId, volumeNumber, groupChapters, monitoredOnly, userInvokedSearch, false);
                    }
                    catch (Exception ex)
                    {
                        _logger.Error(ex, "Unable to search for chapters in volume {0} of [{1}]", volumeNumber, seriesId);
                        continue;
                    }
                }
                else
                {
                    var chapter = groupChapters.First();

                    try
                    {
                        decisions = await _releaseSearchService.ChapterSearch(chapter, userInvokedSearch, false);
                    }
                    catch (Exception ex)
                    {
                        _logger.Error(ex, "Unable to search for chapter: [{0}]", chapter);
                        continue;
                    }
                }

                var processed = await _processDownloadDecisions.ProcessDecisions(decisions);

                downloadedCount += processed.Grabbed.Count;
            }

            _logger.ProgressInfo("Completed search for {0} chapters. {1} reports downloaded.", chapters.Count, downloadedCount);
        }

        private bool IsMonitored(bool chapterMonitored, bool seriesMonitored)
        {
            return chapterMonitored && seriesMonitored;
        }

        public void Execute(ChapterSearchCommand message)
        {
            foreach (var chapterId in message.ChapterIds)
            {
                var decisions = _releaseSearchService.ChapterSearch(chapterId, message.Trigger == CommandTrigger.Manual, false).GetAwaiter().GetResult();
                var processed = _processDownloadDecisions.ProcessDecisions(decisions).GetAwaiter().GetResult();

                _logger.ProgressInfo("Chapter search completed. {0} reports downloaded.", processed.Grabbed.Count);
            }
        }

        public void Execute(MissingChapterSearchCommand message)
        {
            var monitored = message.Monitored;
            List<Chapter> chapters;

            if (message.SeriesId.HasValue)
            {
                chapters = _chapterService.GetChapterBySeries(message.SeriesId.Value)
                                          .Where(e => e.Monitored == monitored &&
                                                 !e.HasFile &&
                                                 e.ReleaseDateUtc.HasValue &&
                                                 e.ReleaseDateUtc.Value.Before(DateTime.UtcNow))
                                          .ToList();
            }
            else
            {
                var pagingSpec = new PagingSpec<Chapter>
                                 {
                                     Page = 1,
                                     PageSize = 1000000,
                                     SortDirection = SortDirection.Ascending,
                                     SortKey = "Id"
                                 };

                if (monitored)
                {
                    pagingSpec.FilterExpressions.Add(v => v.Monitored == true && v.Series.Monitored == true);
                }
                else
                {
                    pagingSpec.FilterExpressions.Add(v => v.Monitored == false || v.Series.Monitored == false);
                }

                if (message.SeriesIds?.Any() == true)
                {
                    pagingSpec.FilterExpressions.Add(e => message.SeriesIds.Contains(e.SeriesId));
                }

                if (message.QualityProfileIds?.Any() == true)
                {
                    pagingSpec.FilterExpressions.Add(e => message.QualityProfileIds.Contains(e.Series.QualityProfileId));
                }

                if (message.SeriesType?.Any() == true)
                {
                    pagingSpec.FilterExpressions.Add(e => message.SeriesType.Contains(e.Series.SeriesType));
                }

                chapters = _chapterService.ChaptersWithoutFiles(pagingSpec, true, message.SeriesTags).Records.ToList();
            }

            var queue = GetQueuedChapterIds();
            var missing = chapters.Where(e => !queue.Contains(e.Id)).ToList();

            SearchForBulkChapters(missing, monitored, message.Trigger == CommandTrigger.Manual).GetAwaiter().GetResult();
        }

        public void Execute(CutoffUnmetChapterSearchCommand message)
        {
            var monitored = message.Monitored;

            var pagingSpec = new PagingSpec<Chapter>
                             {
                                 Page = 1,
                                 PageSize = 100000,
                                 SortDirection = SortDirection.Ascending,
                                 SortKey = "Id"
                             };

            if (message.SeriesId.HasValue)
            {
                var seriesId = message.SeriesId.Value;
                pagingSpec.FilterExpressions.Add(v => v.SeriesId == seriesId);
            }

            if (monitored)
            {
                pagingSpec.FilterExpressions.Add(v => v.Monitored == true && v.Series.Monitored == true);
            }
            else
            {
                pagingSpec.FilterExpressions.Add(v => v.Monitored == false || v.Series.Monitored == false);
            }

            if (message.SeriesIds?.Any() == true)
            {
                pagingSpec.FilterExpressions.Add(e => message.SeriesIds.Contains(e.SeriesId));
            }

            if (message.QualityProfileIds?.Any() == true)
            {
                pagingSpec.FilterExpressions.Add(e => message.QualityProfileIds.Contains(e.Series.QualityProfileId));
            }

            if (message.SeriesType?.Any() == true)
            {
                pagingSpec.FilterExpressions.Add(e => message.SeriesType.Contains(e.Series.SeriesType));
            }

            var chapters = _chapterCutoffService.ChaptersWhereCutoffUnmet(pagingSpec, message.SeriesTags, message.Quality).Records.ToList();
            var queue = GetQueuedChapterIds();
            var cutoffUnmet = chapters.Where(e => !queue.Contains(e.Id)).ToList();

            SearchForBulkChapters(cutoffUnmet, monitored, message.Trigger == CommandTrigger.Manual).GetAwaiter().GetResult();
        }

        private List<int> GetQueuedChapterIds()
        {
            return _queueService.GetQueue()
                .Where(q => q.Chapters.Any())
                .SelectMany(q => q.Chapters.Select(e => e.Id))
                .ToList();
        }
    }
}
