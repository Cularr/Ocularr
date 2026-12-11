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
using NzbDrone.Core.Works;

namespace NzbDrone.Core.IndexerSearch
{
    public class ChapterSearchService : IExecute<ChapterSearchCommand>,
                                        IExecute<MissingChapterSearchCommand>,
                                        IExecute<CutoffUnmetChapterSearchCommand>
    {
        private readonly ISearchForReleases _releaseSearchService;
        private readonly IProcessDownloadDecisions _processDownloadDecisions;
        private readonly IWorkService _workService;
        private readonly IWorkCutoffService _workCutoffService;
        private readonly ISeriesService _seriesService;
        private readonly IQueueService _queueService;
        private readonly Logger _logger;

        public ChapterSearchService(ISearchForReleases releaseSearchService,
                                    IProcessDownloadDecisions processDownloadDecisions,
                                    IWorkService workService,
                                    IWorkCutoffService workCutoffService,
                                    ISeriesService seriesService,
                                    IQueueService queueService,
                                    Logger logger)
        {
            _releaseSearchService = releaseSearchService;
            _processDownloadDecisions = processDownloadDecisions;
            _workService = workService;
            _workCutoffService = workCutoffService;
            _seriesService = seriesService;
            _queueService = queueService;
            _logger = logger;
        }

        private async Task SearchForBulkChapters(List<Work> works, bool monitoredOnly, bool userInvokedSearch, ICollection<int> queuedIds = null)
        {
            var seriesById = works.Select(w => w.SeriesId).Distinct().ToDictionary(id => id, id => _seriesService.GetSeries(id));
            works = works.GroupBy(w => w.Id)
                         .Select(g => WorkOwner.PickOwner(g, seriesById))
                         .ToList();

            _logger.ProgressInfo("Performing search for {0} works", works.Count);
            var downloadedCount = 0;
            var groups = new List<ChapterSearchGroup>();

            foreach (var seriesGroup in works.GroupBy(e => e.SeriesId))
            {
                var series = seriesById[seriesGroup.Key];
                var seriesWorks = _workService.GetSeriesWorks(seriesGroup.Key);
                var seriesSearch = seriesGroup.ToList();

                if (series.SeriesType == SeriesType.Magazine)
                {
                    seriesSearch = seriesSearch.SelectMany(w => GetIssues(seriesWorks, w))
                                               .DistinctBy(w => w.Id)
                                               .Where(w => queuedIds == null || !queuedIds.Contains(w.Id))
                                               .ToList();
                }

                foreach (var volumeGroup in seriesSearch.GroupBy(w => GetVolume(seriesWorks, w, series.SelectedCollectionId)))
                {
                    groups.Add(new ChapterSearchGroup
                    {
                        SeriesId = seriesGroup.Key,
                        Volume = volumeGroup.Key,
                        Works = volumeGroup.ToList()
                    });
                }
            }

            foreach (var group in groups.OrderBy(g => g.Works.Min(e => e.LastSearchTime ?? DateTime.MinValue)))
            {
                var decisions = new List<DownloadDecision>();

                if (group.Volume != null && group.Works.Count > 1)
                {
                    try
                    {
                        decisions = await _releaseSearchService.VolumeSearch(group.Volume, group.Works, monitoredOnly, userInvokedSearch, false);
                    }
                    catch (Exception ex)
                    {
                        _logger.Error(ex, "Unable to search for volume {0} of [{1}]", group.Volume, group.SeriesId);
                        continue;
                    }
                }
                else
                {
                    foreach (var work in group.Works)
                    {
                        try
                        {
                            decisions.AddRange(await _releaseSearchService.WorkSearch(work, userInvokedSearch, false));
                        }
                        catch (Exception ex)
                        {
                            _logger.Error(ex, "Unable to search for work: [{0}]", work);
                        }
                    }
                }

                var processed = await _processDownloadDecisions.ProcessDecisions(decisions);

                downloadedCount += processed.Grabbed.Count;
            }

            _logger.ProgressInfo("Completed search for {0} works. {1} reports downloaded.", works.Count, downloadedCount);
        }

        private static bool IsWanted(Work work) => work.Monitored && work.InMonitoredEdition;

        private static IEnumerable<Work> GetIssues(SeriesWorks seriesWorks, Work work)
        {
            if (work.Kind is not (WorkKind.Chapter or WorkKind.PartialChapter))
            {
                return new[] { work };
            }

            Work Issue(Work w) => seriesWorks.GetAncestors(w).FirstOrDefault(p => p.Kind == WorkKind.Magazine && p.InEdition);

            var issue = Issue(work);

            if (issue != null)
            {
                return new[] { issue };
            }

            var issues = seriesWorks.GetChildren(work)
                                    .Where(p => p.Kind == WorkKind.PartialChapter && p.FileState == WorkFileState.Missing)
                                    .Select(Issue)
                                    .Where(i => i != null)
                                    .ToList();

            return issues.Any() ? issues : new[] { work };
        }

        private static Work GetVolume(SeriesWorks seriesWorks, Work work, int? selectedCollectionId)
        {
            if (work.Kind == WorkKind.Volume)
            {
                return work;
            }

            var number = work.Kind == WorkKind.Magazine ? null : seriesWorks.GetVolumeNumber(work, selectedCollectionId);

            return number.HasValue
                ? seriesWorks.GetVolumes(work).FirstOrDefault(p => p.EffectiveNumber == number)
                : null;
        }

        private bool IsMonitored(bool chapterMonitored, bool seriesMonitored)
        {
            return chapterMonitored && seriesMonitored;
        }

        public void Execute(ChapterSearchCommand message)
        {
            var works = message.SeriesId.HasValue
                ? _workService.GetWorks(message.SeriesId.Value, message.WorkIds)
                : _workService.GetWorks(message.WorkIds);

            foreach (var work in works)
            {
                var decisions = _releaseSearchService.WorkSearch(work, message.Trigger == CommandTrigger.Manual, false).GetAwaiter().GetResult();
                var processed = _processDownloadDecisions.ProcessDecisions(decisions).GetAwaiter().GetResult();

                _logger.ProgressInfo("Chapter search completed. {0} reports downloaded.", processed.Grabbed.Count);
            }
        }

        public void Execute(MissingChapterSearchCommand message)
        {
            var monitored = message.Monitored;
            List<Work> chapters;

            if (message.SeriesId.HasValue)
            {
                chapters = _workService.GetWorksBySeries(message.SeriesId.Value)
                                          .Where(e => IsWanted(e) == monitored &&
                                                 (monitored || e.InEdition) &&
                                                 e.Kind != WorkKind.PartialChapter &&
                                                 !e.HasFile &&
                                                 (!e.ReleaseDateUtc.HasValue || e.ReleaseDateUtc.Value.Before(DateTime.UtcNow)))
                                          .ToList();
            }
            else
            {
                var pagingSpec = new PagingSpec<Work>
                                 {
                                     Page = 1,
                                     PageSize = 1000000,
                                     SortDirection = SortDirection.Ascending,
                                     SortKey = "Id"
                                 };

                if (monitored)
                {
                    pagingSpec.FilterExpressions.Add(v => v.Monitored == true && v.InMonitoredEdition == true);
                }
                else
                {
                    pagingSpec.FilterExpressions.Add(v => v.Monitored == false || v.InMonitoredEdition == false);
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

                if (message.Ordering?.Any() == true)
                {
                    pagingSpec.FilterExpressions.Add(e => message.Ordering.Contains(e.Series.Ordering));
                }

                if (message.Kind?.Any() == true)
                {
                    pagingSpec.FilterExpressions.Add(e => message.Kind.Contains(e.Kind));
                }

                chapters = _workService.WorksWithoutFiles(pagingSpec, true, message.SeriesTags).Records.ToList();
            }

            var queue = GetQueuedWorkIds();
            var missing = chapters.Where(e => !queue.Contains(e.Id)).ToList();

            SearchForBulkChapters(missing, monitored, message.Trigger == CommandTrigger.Manual, queue).GetAwaiter().GetResult();
        }

        public void Execute(CutoffUnmetChapterSearchCommand message)
        {
            var monitored = message.Monitored;

            var pagingSpec = new PagingSpec<Work>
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
                pagingSpec.FilterExpressions.Add(v => v.Monitored == true && v.InMonitoredEdition == true);
            }
            else
            {
                pagingSpec.FilterExpressions.Add(v => v.Monitored == false || v.InMonitoredEdition == false);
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

            if (message.Ordering?.Any() == true)
            {
                pagingSpec.FilterExpressions.Add(e => message.Ordering.Contains(e.Series.Ordering));
            }

            if (message.Kind?.Any() == true)
            {
                pagingSpec.FilterExpressions.Add(e => message.Kind.Contains(e.Kind));
            }

            pagingSpec.FilterExpressions.Add(e => e.Kind != WorkKind.PartialChapter);

            var chapters = _workCutoffService.WorksWhereCutoffUnmet(pagingSpec, message.SeriesTags, message.Quality).Records.ToList();
            var queue = GetQueuedWorkIds();
            var cutoffUnmet = chapters.Where(e => !queue.Contains(e.Id)).ToList();

            SearchForBulkChapters(cutoffUnmet, monitored, message.Trigger == CommandTrigger.Manual, queue).GetAwaiter().GetResult();
        }

        private List<int> GetQueuedWorkIds()
        {
            return _queueService.GetQueue()
                .Where(q => q.Works.Any())
                .SelectMany(q => q.Works.Select(e => e.Id))
                .ToList();
        }
    }
}
