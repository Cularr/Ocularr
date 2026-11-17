using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Crypto;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Configuration.Events;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download.Aggregation;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Jobs;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Queue;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Download.Pending
{
    public interface IPendingReleaseService
    {
        void Add(DownloadDecision decision, PendingReleaseReason reason);
        void AddMany(List<Tuple<DownloadDecision, PendingReleaseReason>> decisions);
        List<ReleaseInfo> GetPending();
        List<RemoteWork> GetPendingRemoteWorks(int seriesId);
        List<Queue.Queue> GetPendingQueue();
        Queue.Queue FindPendingQueueItem(int queueId);
        void RemovePendingQueueItems(int queueId);
        RemoteWork OldestPendingRelease(int seriesId, int[] workIds);
        List<Queue.Queue> GetPendingQueueObsolete();
        Queue.Queue FindPendingQueueItemObsolete(int queueId);
        void RemovePendingQueueItemsObsolete(int queueId);
    }

    public class PendingReleaseService : IPendingReleaseService,
                                         IHandle<SeriesEditedEvent>,
                                         IHandle<SeriesUpdatedEvent>,
                                         IHandle<SeriesDeletedEvent>,
                                         IHandle<ChapterGrabbedEvent>,
                                         IHandle<RssSyncCompleteEvent>,
                                         IHandle<QualityProfileUpdatedEvent>,
                                         IHandle<ConfigSavedEvent>,
                                         IHandle<ApplicationStartedEvent>
    {
        private readonly IIndexerStatusService _indexerStatusService;
        private readonly IPendingReleaseRepository _repository;
        private readonly ISeriesService _seriesService;
        private readonly IParsingService _parsingService;
        private readonly IDelayProfileService _delayProfileService;
        private readonly ITaskManager _taskManager;
        private readonly IConfigService _configService;
        private readonly ICustomFormatCalculationService _formatCalculator;
        private readonly IRemoteWorkAggregationService _aggregationService;
        private readonly IDownloadClientFactory _downloadClientFactory;
        private readonly IIndexerFactory _indexerFactory;
        private readonly IEventAggregator _eventAggregator;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        private List<PendingRelease> _pendingReleases = new();

        public PendingReleaseService(IIndexerStatusService indexerStatusService,
                                    IPendingReleaseRepository repository,
                                    ISeriesService seriesService,
                                    IParsingService parsingService,
                                    IDelayProfileService delayProfileService,
                                    ITaskManager taskManager,
                                    IConfigService configService,
                                    ICustomFormatCalculationService formatCalculator,
                                    IRemoteWorkAggregationService aggregationService,
                                    IDownloadClientFactory downloadClientFactory,
                                    IIndexerFactory indexerFactory,
                                    IEventAggregator eventAggregator,
                                    IWorkService workService,
                                    Logger logger)
        {
            _indexerStatusService = indexerStatusService;
            _repository = repository;
            _seriesService = seriesService;
            _parsingService = parsingService;
            _delayProfileService = delayProfileService;
            _taskManager = taskManager;
            _configService = configService;
            _formatCalculator = formatCalculator;
            _aggregationService = aggregationService;
            _downloadClientFactory = downloadClientFactory;
            _indexerFactory = indexerFactory;
            _eventAggregator = eventAggregator;
            _workService = workService;
            _logger = logger;
        }

        public void Add(DownloadDecision decision, PendingReleaseReason reason)
        {
            AddMany(new List<Tuple<DownloadDecision, PendingReleaseReason>> { Tuple.Create(decision, reason) });
        }

        public void AddMany(List<Tuple<DownloadDecision, PendingReleaseReason>> decisions)
        {
            foreach (var seriesDecisions in decisions.GroupBy(v => v.Item1.RemoteWork.Series.Id))
            {
                var series = seriesDecisions.First().Item1.RemoteWork.Series;
                var alreadyPending = _pendingReleases.Where(p => p.SeriesId == series.Id).SelectList(s => s.Clone());

                // TODO: Do we need IncludeRemoteWorks?
                alreadyPending = IncludeRemoteWorks(alreadyPending, seriesDecisions.ToDictionaryIgnoreDuplicates(v => v.Item1.RemoteWork.Release.Title, v => v.Item1.RemoteWork));
                var alreadyPendingByChapter = CreateChapterLookup(alreadyPending);

                foreach (var pair in seriesDecisions)
                {
                    var decision = pair.Item1;
                    var reason = pair.Item2;

                    var workIds = decision.RemoteWork.Works.Select(e => e.Id);

                    var existingReports = workIds.SelectMany(v => alreadyPendingByChapter[v])
                                                    .Distinct().ToList();

                    var matchingReports = existingReports.Where(MatchingReleasePredicate(decision.RemoteWork.Release)).ToList();

                    if (matchingReports.Any())
                    {
                        var matchingReport = matchingReports.First();

                        if (matchingReport.Reason != reason)
                        {
                            if (matchingReport.Reason == PendingReleaseReason.DownloadClientUnavailable)
                            {
                                _logger.Debug("The release {0} is already pending with reason {1}, not changing reason", decision.RemoteWork, matchingReport.Reason);
                            }
                            else
                            {
                                _logger.Debug("The release {0} is already pending with reason {1}, changing to {2}", decision.RemoteWork, matchingReport.Reason, reason);
                                matchingReport.Reason = reason;
                                _repository.Update(matchingReport);
                            }
                        }
                        else
                        {
                            _logger.Debug("The release {0} is already pending with reason {1}, not adding again", decision.RemoteWork, reason);
                        }

                        if (matchingReports.Count > 1)
                        {
                            _logger.Debug("The release {0} had {1} duplicate pending, removing duplicates.", decision.RemoteWork, matchingReports.Count - 1);

                            foreach (var duplicate in matchingReports.Skip(1))
                            {
                                _repository.Delete(duplicate.Id);
                                alreadyPending.Remove(duplicate);
                                alreadyPendingByChapter = CreateChapterLookup(alreadyPending);
                            }
                        }

                        continue;
                    }

                    _logger.Debug("Adding release {0} to pending releases with reason {1}", decision.RemoteWork, reason);
                    Insert(decision, reason);
                }
            }

            UpdatePendingReleases();
        }

        public List<ReleaseInfo> GetPending()
        {
            var releases = _repository.All().Select(p =>
            {
                var release = p.Release;

                release.PendingReleaseReason = p.Reason;

                return release;
            }).ToList();

            if (releases.Any())
            {
                releases = FilterBlockedIndexers(releases);
            }

            return releases;
        }

        public List<RemoteWork> GetPendingRemoteWorks(int seriesId)
        {
            return _pendingReleases.Where(p => p.SeriesId == seriesId).Select(p => p.RemoteWork).ToList();
        }

        public List<Queue.Queue> GetPendingQueue()
        {
            var queued = new List<Queue.Queue>();
            var nextRssSync = new Lazy<DateTime>(() => _taskManager.GetNextExecution(typeof(RssSyncCommand)));
            var pendingReleases = _pendingReleases.Where(p => p.Reason != PendingReleaseReason.Fallback).ToList();

            foreach (var pendingRelease in pendingReleases)
            {
                if (pendingRelease.RemoteWork.Works.Empty())
                {
                    var noChapterItem = GetQueueItem(pendingRelease, nextRssSync, []);

                    noChapterItem.ErrorMessage = "Unable to find matching chapter(s)";

                    queued.Add(noChapterItem);

                    continue;
                }

                queued.Add(GetQueueItem(pendingRelease, nextRssSync, pendingRelease.RemoteWork.Works));
            }

            // Return best quality release for each chapter group, this may result in multiple for the same chapter if the chapters in each release differ
            var deduped = queued.Where(q => q.Works.Any()).GroupBy(q => q.Works.Select(e => e.Id)).Select(g =>
            {
                var series = g.First().Series;

                return g.OrderByDescending(e => e.Quality, new QualityModelComparer(series.QualityProfile))
                        .ThenBy(q => PrioritizeDownloadProtocol(q.Series, q.Protocol))
                        .First();
            });

            return deduped.ToList();
        }

        public List<Queue.Queue> GetPendingQueueObsolete()
        {
            var queued = new List<Queue.Queue>();
            var nextRssSync = new Lazy<DateTime>(() => _taskManager.GetNextExecution(typeof(RssSyncCommand)));
            var pendingReleases = _pendingReleases.Where(p => p.Reason != PendingReleaseReason.Fallback).ToList();

            foreach (var pendingRelease in pendingReleases)
            {
                if (pendingRelease.RemoteWork.Works.Empty())
                {
                    var noChapterItem = GetQueueItem(pendingRelease, nextRssSync, (Work)null);

                    noChapterItem.ErrorMessage = "Unable to find matching chapter(s)";

                    queued.Add(noChapterItem);

                    continue;
                }

                foreach (var chapter in pendingRelease.RemoteWork.Works)
                {
                    queued.Add(GetQueueItem(pendingRelease, nextRssSync, chapter));
                }
            }

            var deduped = queued.Where(q => q.Works.Any()).GroupBy(q => q.Works.First().Id).Select(g =>
            {
                var series = g.First().Series;

                return g.OrderByDescending(e => e.Quality, new QualityModelComparer(series.QualityProfile))
                    .ThenBy(q => PrioritizeDownloadProtocol(q.Series, q.Protocol))
                    .First();
            });

            return deduped.ToList();
        }

        public Queue.Queue FindPendingQueueItem(int queueId)
        {
            return GetPendingQueue().SingleOrDefault(p => p.Id == queueId);
        }

        public Queue.Queue FindPendingQueueItemObsolete(int queueId)
        {
            return GetPendingQueueObsolete().SingleOrDefault(p => p.Id == queueId);
        }

        public void RemovePendingQueueItems(int queueId)
        {
            var targetItem = FindPendingRelease(queueId);
            var seriesReleases = _repository.AllBySeriesId(targetItem.SeriesId);

            var releasesToRemove = seriesReleases.Where(
                c => c.ParsedWorkInfo.VolumeNumbers.SequenceEqual(targetItem.ParsedWorkInfo.VolumeNumbers) &&
                     c.ParsedWorkInfo.ChapterNumbers.SequenceEqual(targetItem.ParsedWorkInfo.ChapterNumbers) &&
                     Work.LabelsMatch(c.ParsedWorkInfo.IssueLabel, targetItem.ParsedWorkInfo.IssueLabel) &&
                     c.ParsedWorkInfo.WorkId == targetItem.ParsedWorkInfo.WorkId);

            _repository.DeleteMany(releasesToRemove.Select(c => c.Id));

            UpdatePendingReleases();
        }

        public void RemovePendingQueueItemsObsolete(int queueId)
        {
            var targetItem = FindPendingReleaseObsolete(queueId);
            var seriesReleases = _repository.AllBySeriesId(targetItem.SeriesId);

            var releasesToRemove = seriesReleases.Where(
                c => c.ParsedWorkInfo.VolumeNumbers.SequenceEqual(targetItem.ParsedWorkInfo.VolumeNumbers) &&
                     c.ParsedWorkInfo.ChapterNumbers.SequenceEqual(targetItem.ParsedWorkInfo.ChapterNumbers) &&
                     Work.LabelsMatch(c.ParsedWorkInfo.IssueLabel, targetItem.ParsedWorkInfo.IssueLabel) &&
                     c.ParsedWorkInfo.WorkId == targetItem.ParsedWorkInfo.WorkId);

            _repository.DeleteMany(releasesToRemove.Select(c => c.Id));

            UpdatePendingReleases();
        }

        public RemoteWork OldestPendingRelease(int seriesId, int[] workIds)
        {
            var seriesReleases = GetPendingReleases(seriesId);

            return seriesReleases.Select(r => r.RemoteWork)
                                 .Where(r => r.Works.Select(e => e.Id).Intersect(workIds).Any())
                                 .MaxBy(p => p.Release.AgeHours);
        }

        private ILookup<int, PendingRelease> CreateChapterLookup(IEnumerable<PendingRelease> alreadyPending)
        {
            return alreadyPending.SelectMany(v => v.RemoteWork.Works
                                                   .Select(d => new { Chapter = d, PendingRelease = v }))
                                 .ToLookup(v => v.Chapter.Id, v => v.PendingRelease);
        }

        private List<ReleaseInfo> FilterBlockedIndexers(List<ReleaseInfo> releases)
        {
            var blockedIndexers = new HashSet<int>(_indexerStatusService.GetBlockedProviders().Select(v => v.ProviderId));

            return releases.Where(release => !blockedIndexers.Contains(release.IndexerId)).ToList();
        }

        private List<PendingRelease> GetPendingReleases()
        {
            return _pendingReleases;
        }

        private List<PendingRelease> GetPendingReleases(int seriesId)
        {
            return _pendingReleases.Where(p => p.SeriesId == seriesId).ToList();
        }

        private List<PendingRelease> IncludeRemoteWorks(List<PendingRelease> releases, Dictionary<string, RemoteWork> knownRemoteWorks = null)
        {
            var result = new List<PendingRelease>();

            var seriesMap = new Dictionary<int, Series>();

            if (knownRemoteWorks != null)
            {
                foreach (var series in knownRemoteWorks.Values.Select(v => v.Series))
                {
                    seriesMap.TryAdd(series.Id, series);
                }
            }

            foreach (var series in _seriesService.GetSeries(releases.Select(v => v.SeriesId).Distinct().Where(v => !seriesMap.ContainsKey(v))))
            {
                seriesMap[series.Id] = series;
            }

            foreach (var release in releases)
            {
                var series = seriesMap.GetValueOrDefault(release.SeriesId);

                // Just in case the series was removed, but wasn't cleaned up yet (housekeeper will clean it up)
                if (series == null)
                {
                    continue;
                }

                // Languages will be empty if added before upgrading to v4, reparsing the languages if they're empty will set it to Unknown or better.
                if (release.ParsedWorkInfo.Languages.Empty())
                {
                    release.ParsedWorkInfo.Languages = LanguageParser.ParseLanguages(release.Title);
                }

                release.RemoteWork = new RemoteWork
                {
                    Series = series,
                    SeriesMatchType = release.AdditionalInfo?.SeriesMatchType ?? SeriesMatchType.Unknown,
                    ReleaseSource = release.AdditionalInfo?.ReleaseSource ?? ReleaseSourceType.Unknown,
                    ParsedWorkInfo = release.ParsedWorkInfo,
                    Release = release.Release,
                    Works = new List<Work>()
                };

                if (knownRemoteWorks != null && knownRemoteWorks.TryGetValue(release.Release.Title, out var knownRemoteWork))
                {
                    release.RemoteWork.Works = knownRemoteWork.Works;
                    release.RemoteWork.SeriesWorks = knownRemoteWork.SeriesWorks;
                }
                else if (ValidateParsedWorkInfo.ValidateForSeriesType(release.ParsedWorkInfo, series))
                {
                    try
                    {
                        var remoteWork = _parsingService.Map(release.ParsedWorkInfo, series);

                        release.RemoteWork.Works = remoteWork.Works;
                        release.RemoteWork.SeriesWorks = remoteWork.SeriesWorks;
                    }
                    catch (InvalidOperationException ex)
                    {
                        _logger.Debug(ex, ex.Message);
                    }
                }

                _aggregationService.Augment(release.RemoteWork);
                release.RemoteWork.CustomFormats = _formatCalculator.ParseCustomFormat(release.RemoteWork, release.Release.Size);

                result.Add(release);
            }

            return result;
        }

        private Queue.Queue GetQueueItem(PendingRelease pendingRelease, Lazy<DateTime> nextRssSync, List<Work> chapters)
        {
            var ect = pendingRelease.Release.PublishDate.AddMinutes(GetDelay(pendingRelease.RemoteWork));

            if (ect < nextRssSync.Value)
            {
                ect = nextRssSync.Value;
            }
            else
            {
                ect = ect.AddMinutes(_configService.RssSyncInterval);
            }

            var timeLeft = ect.Subtract(DateTime.UtcNow);

            if (timeLeft.TotalSeconds < 0)
            {
                timeLeft = TimeSpan.Zero;
            }

            string downloadClientName = null;
            var indexer = _indexerFactory.Find(pendingRelease.Release.IndexerId);

            if (indexer is { DownloadClientId: > 0 })
            {
                var downloadClient = _downloadClientFactory.Find(indexer.DownloadClientId);

                downloadClientName = downloadClient?.Name;
            }

            var queue = new Queue.Queue
            {
                Id = GetQueueId(pendingRelease),
                Series = pendingRelease.RemoteWork.Series,
                Works = chapters,
                VolumeWorkIds = pendingRelease.RemoteWork.SeriesWorks?.GetVolumeIds(chapters) ?? [],
                Languages = pendingRelease.RemoteWork.Languages,
                Quality = pendingRelease.RemoteWork.ParsedWorkInfo.Quality,
                Title = pendingRelease.Title,
                Size = pendingRelease.RemoteWork.Release.Size,
                SizeLeft = pendingRelease.RemoteWork.Release.Size,
                RemoteWork = pendingRelease.RemoteWork,
                TimeLeft = timeLeft,
                EstimatedCompletionTime = ect,
                Added = pendingRelease.Added,
                Status = Enum.TryParse(pendingRelease.Reason.ToString(), out QueueStatus outValue) ? outValue : QueueStatus.Unknown,
                Protocol = pendingRelease.RemoteWork.Release.DownloadProtocol,
                Indexer = pendingRelease.RemoteWork.Release.Indexer,
                DownloadClient = downloadClientName
            };

            return queue;
        }

        private Queue.Queue GetQueueItem(PendingRelease pendingRelease, Lazy<DateTime> nextRssSync, Work chapter)
        {
            var ect = pendingRelease.Release.PublishDate.AddMinutes(GetDelay(pendingRelease.RemoteWork));

            if (ect < nextRssSync.Value)
            {
                ect = nextRssSync.Value;
            }
            else
            {
                ect = ect.AddMinutes(_configService.RssSyncInterval);
            }

            var timeLeft = ect.Subtract(DateTime.UtcNow);

            if (timeLeft.TotalSeconds < 0)
            {
                timeLeft = TimeSpan.Zero;
            }

            string downloadClientName = null;
            var indexer = _indexerFactory.Find(pendingRelease.Release.IndexerId);

            if (indexer is { DownloadClientId: > 0 })
            {
                var downloadClient = _downloadClientFactory.Find(indexer.DownloadClientId);

                downloadClientName = downloadClient?.Name;
            }

            var queue = new Queue.Queue
            {
                Id = GetQueueId(pendingRelease, chapter),
                Series = pendingRelease.RemoteWork.Series,
                Works = chapter == null ? new List<Work>() : new List<Work> { chapter },
                VolumeWorkIds = chapter == null ? [] : pendingRelease.RemoteWork.SeriesWorks?.GetVolumeIds([chapter]) ?? [],
                Languages = pendingRelease.RemoteWork.Languages,
                Quality = pendingRelease.RemoteWork.ParsedWorkInfo.Quality,
                Title = pendingRelease.Title,
                Size = pendingRelease.RemoteWork.Release.Size,
                SizeLeft = pendingRelease.RemoteWork.Release.Size,
                RemoteWork = pendingRelease.RemoteWork,
                TimeLeft = timeLeft,
                EstimatedCompletionTime = ect,
                Added = pendingRelease.Added,
                Status = Enum.TryParse(pendingRelease.Reason.ToString(), out QueueStatus outValue) ? outValue : QueueStatus.Unknown,
                Protocol = pendingRelease.RemoteWork.Release.DownloadProtocol,
                Indexer = pendingRelease.RemoteWork.Release.Indexer,
                DownloadClient = downloadClientName
            };

            return queue;
        }

        private void Insert(DownloadDecision decision, PendingReleaseReason reason)
        {
            _repository.Insert(new PendingRelease
            {
                SeriesId = decision.RemoteWork.Series.Id,
                ParsedWorkInfo = decision.RemoteWork.ParsedWorkInfo,
                Release = decision.RemoteWork.Release,
                Title = decision.RemoteWork.Release.Title,
                Added = DateTime.UtcNow,
                Reason = reason,
                AdditionalInfo = new PendingReleaseAdditionalInfo
                {
                    SeriesMatchType = decision.RemoteWork.SeriesMatchType,
                    ReleaseSource = decision.RemoteWork.ReleaseSource
                }
            });
        }

        private void Delete(PendingRelease pendingRelease)
        {
            _repository.Delete(pendingRelease);
        }

        private int GetDelay(RemoteWork remoteWork)
        {
            var delayProfile = _delayProfileService.AllForTags(remoteWork.Series.Tags).OrderBy(d => d.Order).First();
            var delay = delayProfile.GetProtocolDelay(remoteWork.Release.DownloadProtocol);
            var minimumAge = _configService.MinimumAge;

            return new[] { delay, minimumAge }.Max();
        }

        private void RemoveGrabbed(RemoteWork remoteWork)
        {
            var pendingReleases = GetPendingReleases(remoteWork.Series.Id);

            if (pendingReleases.Empty())
            {
                return;
            }

            var seriesWorks = remoteWork.SeriesWorks ?? _workService.GetSeriesWorks(remoteWork.Series.Id);
            var existingReports = pendingReleases.Where(r => !remoteWork.ParsedWorkInfo.IsOtherSplitPart(r.RemoteWork.ParsedWorkInfo) && seriesWorks.Overlaps(r.RemoteWork.Works, remoteWork.Works))
                                                 .ToList();

            if (existingReports.Empty())
            {
                return;
            }

            var profile = remoteWork.Series.QualityProfile;

            foreach (var existingReport in existingReports)
            {
                var compare = new QualityModelComparer(profile).Compare(remoteWork.ParsedWorkInfo.Quality,
                                                                        existingReport.RemoteWork.ParsedWorkInfo.Quality);

                // Only remove lower/equal quality pending releases
                // It is safer to retry these releases on the next round than remove it and try to re-add it (if its still in the feed)
                if (compare >= 0)
                {
                    _logger.Debug("Removing previously pending release, as it was grabbed.");
                    Delete(existingReport);
                }
            }
        }

        private void RemoveRejected(List<DownloadDecision> rejected)
        {
            _logger.Debug("Removing failed releases from pending");
            var pending = GetPendingReleases();

            foreach (var rejectedRelease in rejected)
            {
                var matching = pending.Where(MatchingReleasePredicate(rejectedRelease.RemoteWork.Release));

                foreach (var pendingRelease in matching)
                {
                    _logger.Debug("Removing previously pending release, as it has now been rejected.");
                    Delete(pendingRelease);
                }
            }
        }

        private PendingRelease FindPendingRelease(int queueId)
        {
            return GetPendingReleases().First(p => GetQueueId(p) == queueId);
        }

        private PendingRelease FindPendingReleaseObsolete(int queueId)
        {
            return GetPendingReleases().First(p => p.RemoteWork.Works.Any(e => queueId == GetQueueId(p, e)));
        }

        private int GetQueueId(PendingRelease pendingRelease)
        {
            return HashConverter.GetHashInt31(string.Format("pending-{0}", pendingRelease.Id));
        }

        private int GetQueueId(PendingRelease pendingRelease, Work chapter)
        {
            return HashConverter.GetHashInt31(string.Format("pending-{0}-ep{1}", pendingRelease.Id, chapter?.Id ?? 0));
        }

        private int PrioritizeDownloadProtocol(Series series, DownloadProtocol downloadProtocol)
        {
            var delayProfile = _delayProfileService.BestForTags(series.Tags);

            return delayProfile.GetProtocolRank(downloadProtocol);
        }

        private void UpdatePendingReleases()
        {
            _pendingReleases = IncludeRemoteWorks(_repository.All().ToList());

            _eventAggregator.PublishEvent(new PendingReleasesUpdatedEvent());
        }

        public void Handle(SeriesEditedEvent message)
        {
            UpdatePendingReleases();
        }

        public void Handle(SeriesUpdatedEvent message)
        {
            UpdatePendingReleases();
        }

        public void Handle(SeriesDeletedEvent message)
        {
            _repository.DeleteBySeriesIds(message.Series.Select(m => m.Id).ToList());
            UpdatePendingReleases();
        }

        public void Handle(ChapterGrabbedEvent message)
        {
            RemoveGrabbed(message.Chapter);
            UpdatePendingReleases();
        }

        public void Handle(RssSyncCompleteEvent message)
        {
            RemoveRejected(message.ProcessedDecisions.Rejected);
            UpdatePendingReleases();
        }

        public void Handle(QualityProfileUpdatedEvent message)
        {
            UpdatePendingReleases();
        }

        public void Handle(ApplicationStartedEvent message)
        {
            UpdatePendingReleases();
        }

        public void Handle(ConfigSavedEvent message)
        {
            UpdatePendingReleases();
        }

        private static Func<PendingRelease, bool> MatchingReleasePredicate(ReleaseInfo release)
        {
            return p => p.Title == release.Title &&
                        p.Release.PublishDate == release.PublishDate &&
                        p.Release.Indexer == release.Indexer;
        }
    }
}
