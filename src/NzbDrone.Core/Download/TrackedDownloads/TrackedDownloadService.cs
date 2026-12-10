using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download.Aggregation;
using NzbDrone.Core.Download.History;
using NzbDrone.Core.History;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works.Events;

namespace NzbDrone.Core.Download.TrackedDownloads
{
    public interface ITrackedDownloadService
    {
        TrackedDownload Find(string downloadId);
        void StopTracking(string downloadId);
        void StopTracking(List<string> downloadIds);
        TrackedDownload TrackDownload(DownloadClientDefinition downloadClient, DownloadClientItem downloadItem);
        List<TrackedDownload> GetTrackedDownloads();
        void UpdateTrackable(List<TrackedDownload> trackedDownloads);
        void StopTrackingMissing(int downloadClientId, List<string> downloadIds);
    }

    public class TrackedDownloadService : ITrackedDownloadService,
                                          IHandle<ChapterGrabbedEvent>,
                                          IHandle<WorkInfoRefreshedEvent>,
                                          IHandle<SeriesAddedEvent>,
                                          IHandle<SeriesEditedEvent>,
                                          IHandle<SeriesBulkEditedEvent>,
                                          IHandle<SeriesDeletedEvent>
    {
        private readonly IParsingService _parsingService;
        private readonly IDownloadTitleParser _downloadTitleParser;
        private readonly IHistoryService _historyService;
        private readonly ISeriesService _seriesService;
        private readonly ISeriesExternalLinkService _seriesExternalLinkService;
        private readonly IDownloadHistoryService _downloadHistoryService;
        private readonly IRemoteWorkAggregationService _aggregationService;
        private readonly ICustomFormatCalculationService _formatCalculator;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        private readonly ICached<TrackedDownload> _cache;

        public TrackedDownloadService(IParsingService parsingService,
                                      IDownloadTitleParser downloadTitleParser,
                                      IHistoryService historyService,
                                      ISeriesService seriesService,
                                      ISeriesExternalLinkService seriesExternalLinkService,
                                      IDownloadHistoryService downloadHistoryService,
                                      IRemoteWorkAggregationService aggregationService,
                                      ICustomFormatCalculationService formatCalculator,
                                      IEventAggregator eventAggregator,
                                      ICacheManager cacheManager,
                                      Logger logger)
        {
            _parsingService = parsingService;
            _downloadTitleParser = downloadTitleParser;
            _historyService = historyService;
            _seriesService = seriesService;
            _seriesExternalLinkService = seriesExternalLinkService;
            _downloadHistoryService = downloadHistoryService;
            _aggregationService = aggregationService;
            _formatCalculator = formatCalculator;
            _eventAggregator = eventAggregator;
            _logger = logger;

            _cache = cacheManager.GetCache<TrackedDownload>(GetType());
        }

        public TrackedDownload Find(string downloadId)
        {
            return _cache.Find(downloadId);
        }

        public void StopTracking(string downloadId)
        {
            var trackedDownload = _cache.Find(downloadId);

            _cache.Remove(downloadId);
            _eventAggregator.PublishEvent(new TrackedDownloadsRemovedEvent(new List<TrackedDownload> { trackedDownload }));
        }

        public void StopTracking(List<string> downloadIds)
        {
            var trackedDownloads = new List<TrackedDownload>();

            foreach (var downloadId in downloadIds)
            {
                var trackedDownload = _cache.Find(downloadId);
                _cache.Remove(downloadId);
                trackedDownloads.Add(trackedDownload);
            }

            _eventAggregator.PublishEvent(new TrackedDownloadsRemovedEvent(trackedDownloads));
        }

        public TrackedDownload TrackDownload(DownloadClientDefinition downloadClient, DownloadClientItem downloadItem)
        {
            var existingItem = Find(downloadItem.DownloadId);

            if (existingItem != null && existingItem.State != TrackedDownloadState.Downloading)
            {
                LogItemChange(existingItem, existingItem.DownloadItem, downloadItem);

                existingItem.DownloadItem = downloadItem;
                existingItem.IsTrackable = true;

                return existingItem;
            }

            var trackedDownload = new TrackedDownload
            {
                DownloadClient = downloadClient.Id,
                DownloadItem = downloadItem,
                Protocol = downloadClient.Protocol,
                IsTrackable = true,
                HasNotifiedManualInteractionRequired = existingItem?.HasNotifiedManualInteractionRequired ?? false
            };

            try
            {
                var downloadHistory = _downloadHistoryService.GetLatestDownloadHistoryItem(downloadItem.DownloadId);

                if (downloadHistory != null)
                {
                    var state = GetStateFromHistory(downloadHistory.EventType);
                    trackedDownload.State = state;
                }

                var parsedWorkInfo = _downloadTitleParser.ParseTitle(trackedDownload.DownloadItem);
                UpscaleParser.RemapReleaseQuality(parsedWorkInfo);

                if (parsedWorkInfo != null)
                {
                    trackedDownload.RemoteWork = _downloadTitleParser.PreferGrabbedWorks(downloadItem, downloadHistory is { EventType: DownloadHistoryEventType.DownloadImported }
                        ? _parsingService.Map(parsedWorkInfo, _seriesService.GetSeries(downloadHistory.SeriesId))
                        : _parsingService.Map(parsedWorkInfo, Guid.Empty));
                }

                var historyItems = _historyService.FindByDownloadId(downloadItem.DownloadId)
                    .OrderByDescending(h => h.Date)
                    .ToList();

                if (historyItems.Any())
                {
                    var firstHistoryItem = historyItems.First();
                    var grabbedEvent = historyItems.FirstOrDefault(v => v.EventType == WorkHistoryEventType.Grabbed);

                    trackedDownload.Indexer = grabbedEvent?.Data?.GetValueOrDefault("indexer");
                    trackedDownload.Added = grabbedEvent?.Date;

                    if (parsedWorkInfo == null ||
                        trackedDownload.RemoteWork?.Series == null ||
                        trackedDownload.RemoteWork.Works.Empty())
                    {
                        // Try parsing the original source title and if that fails, try parsing it as a special.
                        // Resolve foreignSeriesId and externalIds from history series to improve match accuracy.
                        var historyForeignSeriesId = Guid.Empty;
                        Dictionary<string, string> historyExternalIds = null;

                        if (firstHistoryItem.SeriesId > 0)
                        {
                            var historySeries = _seriesService.GetSeries(firstHistoryItem.SeriesId);

                            if (historySeries != null)
                            {
                                historyForeignSeriesId = historySeries.ForeignSeriesId;
                                var links = _seriesExternalLinkService.GetBySeriesId(historySeries.Id);

                                if (links.Any())
                                {
                                    historyExternalIds = links.GroupBy(l => l.Name).ToDictionary(g => g.Key, g => g.First().ExternalId);
                                }
                            }
                        }

                        parsedWorkInfo = Parser.Parser.ParseTitle(firstHistoryItem.SourceTitle) ??
                                            _parsingService.ParseSpecialChapterTitle(parsedWorkInfo, firstHistoryItem.SourceTitle, historyForeignSeriesId, externalIds: historyExternalIds);
                        UpscaleParser.RemapReleaseQuality(parsedWorkInfo);

                        if (parsedWorkInfo != null)
                        {
                            trackedDownload.RemoteWork = _parsingService.Map(parsedWorkInfo,
                                firstHistoryItem.SeriesId,
                                historyItems.Where(v => v.EventType == WorkHistoryEventType.Grabbed)
                                    .Select(h => h.WorkId).Distinct());
                        }
                    }

                    if (trackedDownload.RemoteWork != null)
                    {
                        trackedDownload.RemoteWork.Release ??= new ReleaseInfo();
                        trackedDownload.RemoteWork.Release.Indexer = trackedDownload.Indexer;
                        trackedDownload.RemoteWork.Release.Title = trackedDownload.RemoteWork.ParsedWorkInfo?.ReleaseTitle;

                        if (Enum.TryParse(grabbedEvent?.Data?.GetValueOrDefault("indexerFlags"), true, out IndexerFlags flags))
                        {
                            trackedDownload.RemoteWork.Release.IndexerFlags = flags;
                        }

                        if (downloadHistory != null)
                        {
                            trackedDownload.RemoteWork.Release.IndexerId = downloadHistory.IndexerId;
                        }
                    }
                }

                if (trackedDownload.RemoteWork != null)
                {
                    _aggregationService.Augment(trackedDownload.RemoteWork);

                    // Calculate custom formats
                    trackedDownload.RemoteWork.CustomFormats = _formatCalculator.ParseCustomFormat(trackedDownload.RemoteWork, downloadItem.TotalSize);
                }

                WarnIfAmbiguous(trackedDownload);

                // Track it so it can be displayed in the queue even though we can't determine which series it is for
                if (trackedDownload.RemoteWork == null)
                {
                    _logger.Trace("No Chapter found for download '{0}'", trackedDownload.DownloadItem.Title);
                }
            }
            catch (Exception e)
            {
                _logger.Debug(e, "Failed to find chapter for " + downloadItem.Title);

                trackedDownload.Warn("Unable to parse chapters from title");
            }

            LogItemChange(trackedDownload, existingItem?.DownloadItem, trackedDownload.DownloadItem);

            _cache.Set(trackedDownload.DownloadItem.DownloadId, trackedDownload);
            return trackedDownload;
        }

        public List<TrackedDownload> GetTrackedDownloads()
        {
            return _cache.Values.ToList();
        }

        public void UpdateTrackable(List<TrackedDownload> trackedDownloads)
        {
            var untrackable = GetTrackedDownloads().ExceptBy(t => t.DownloadItem.DownloadId, trackedDownloads, t => t.DownloadItem.DownloadId, StringComparer.CurrentCulture).ToList();

            foreach (var trackedDownload in untrackable)
            {
                trackedDownload.IsTrackable = false;
            }
        }

        public void StopTrackingMissing(int downloadClientId, List<string> downloadIds)
        {
            var present = downloadIds.ToHashSet();
            var missing = GetTrackedDownloads().Where(t => t.DownloadClient == downloadClientId && !present.Contains(t.DownloadItem.DownloadId));

            foreach (var trackedDownload in missing)
            {
                _cache.Remove(trackedDownload.DownloadItem.DownloadId);
            }
        }

        private void LogItemChange(TrackedDownload trackedDownload, DownloadClientItem existingItem, DownloadClientItem downloadItem)
        {
            if (existingItem == null ||
                existingItem.Status != downloadItem.Status ||
                existingItem.CanBeRemoved != downloadItem.CanBeRemoved ||
                existingItem.CanMoveFiles != downloadItem.CanMoveFiles)
            {
                _logger.Debug("Tracking '{0}:{1}': ClientState={2}{3} OcularrStage={4} Chapter='{5}' OutputPath={6}.",
                    downloadItem.DownloadClientInfo.Name,
                    downloadItem.Title,
                    downloadItem.Status,
                    downloadItem.CanBeRemoved ? "" : downloadItem.CanMoveFiles ? " (busy)" : " (readonly)",
                    trackedDownload.State,
                    trackedDownload.RemoteWork?.ParsedWorkInfo,
                    downloadItem.OutputPath);
            }
        }

        private void UpdateCachedItem(TrackedDownload trackedDownload)
        {
            var parsedWorkInfo = _downloadTitleParser.ParseTitle(trackedDownload.DownloadItem);
            UpscaleParser.RemapReleaseQuality(parsedWorkInfo);

            trackedDownload.RemoteWork = parsedWorkInfo == null ? null : _downloadTitleParser.PreferGrabbedWorks(trackedDownload.DownloadItem, _parsingService.Map(parsedWorkInfo, Guid.Empty));

            _aggregationService.Augment(trackedDownload.RemoteWork);

            WarnIfAmbiguous(trackedDownload);
        }

        private static void WarnIfAmbiguous(TrackedDownload trackedDownload)
        {
            if (trackedDownload.RemoteWork is { Series: null } && trackedDownload.RemoteWork.AmbiguousSeries.IsAmbiguous())
            {
                trackedDownload.Warn("Unable to import automatically. {0}", trackedDownload.RemoteWork.AmbiguousSeries.ToAmbiguousSeriesMessage());
            }
        }

        private static TrackedDownloadState GetStateFromHistory(DownloadHistoryEventType eventType)
        {
            switch (eventType)
            {
                case DownloadHistoryEventType.DownloadImported:
                    return TrackedDownloadState.Imported;
                case DownloadHistoryEventType.DownloadFailed:
                    return TrackedDownloadState.Failed;
                case DownloadHistoryEventType.DownloadIgnored:
                    return TrackedDownloadState.Ignored;
                default:
                    return TrackedDownloadState.Downloading;
            }
        }

        public void Handle(ChapterGrabbedEvent message)
        {
            if (message.DownloadId.IsNullOrWhiteSpace())
            {
                return;
            }

            var trackedDownload = _cache.Find(message.DownloadId);

            if (trackedDownload is { State: TrackedDownloadState.Imported or
                                            TrackedDownloadState.Failed or
                                            TrackedDownloadState.Ignored })
            {
                _cache.Remove(message.DownloadId);
            }
        }

        public void Handle(WorkInfoRefreshedEvent message)
        {
            var removedWorkIds = message.Removed.Select(e => e.Id).ToHashSet();

            var cachedItems = _cache.Values.Where(t =>
                                        t.RemoteWork?.Works != null &&
                                        t.RemoteWork.Works.Any(e => removedWorkIds.Contains(e.Id)))
                                    .ToList();

            if (cachedItems.Any())
            {
                cachedItems.ForEach(UpdateCachedItem);

                _eventAggregator.PublishEvent(new TrackedDownloadRefreshedEvent(GetTrackedDownloads()));
            }
        }

        public void Handle(SeriesAddedEvent message)
        {
            var cachedItems = _cache.Values
                .Where(t =>
                    t.RemoteWork?.Series == null ||
                    message.Series?.ForeignSeriesId == t.RemoteWork.Series.ForeignSeriesId ||
                    SharesTitle(t.RemoteWork, message.Series))
                .ToList();

            if (cachedItems.Any())
            {
                cachedItems.ForEach(UpdateCachedItem);

                _eventAggregator.PublishEvent(new TrackedDownloadRefreshedEvent(GetTrackedDownloads()));
            }
        }

        public void Handle(SeriesEditedEvent message)
        {
            var cachedItems = _cache.Values
                .Where(t =>
                    t.RemoteWork?.Series != null &&
                    t.RemoteWork.Series.Id == message.Series?.Id)
                .ToList();

            if (cachedItems.Any())
            {
                cachedItems.ForEach(UpdateCachedItem);

                _eventAggregator.PublishEvent(new TrackedDownloadRefreshedEvent(GetTrackedDownloads()));
            }
        }

        public void Handle(SeriesBulkEditedEvent message)
        {
            var seriesIds = message.Series.Select(s => s.Id).ToHashSet();

            var cachedItems = _cache.Values
                .Where(t =>
                    t.RemoteWork?.Series != null &&
                    seriesIds.Contains(t.RemoteWork.Series.Id))
                .ToList();

            if (cachedItems.Any())
            {
                cachedItems.ForEach(UpdateCachedItem);

                _eventAggregator.PublishEvent(new TrackedDownloadRefreshedEvent(GetTrackedDownloads()));
            }
        }

        public void Handle(SeriesDeletedEvent message)
        {
            var seriesIds = message.Series.Select(s => s.Id).ToHashSet();

            var cachedItems = _cache.Values
                .Where(t =>
                    t.RemoteWork != null &&
                    ((t.RemoteWork.Series != null && seriesIds.Contains(t.RemoteWork.Series.Id)) ||
                     (t.RemoteWork.AmbiguousSeries?.Any(a => seriesIds.Contains(a.Id)) ?? false)))
                .ToList();

            if (cachedItems.Any())
            {
                cachedItems.ForEach(UpdateCachedItem);

                _eventAggregator.PublishEvent(new TrackedDownloadRefreshedEvent(GetTrackedDownloads()));
            }
        }

        private static bool SharesTitle(RemoteWork remoteWork, Series series)
        {
            var cleanTitle = remoteWork.ParsedWorkInfo?.SeriesTitle?.CleanSeriesTitle();

            if (cleanTitle.IsNullOrWhiteSpace() || series == null)
            {
                return false;
            }

            return cleanTitle == series.CleanTitle || cleanTitle == series.CleanOriginalTitle;
        }
    }
}
