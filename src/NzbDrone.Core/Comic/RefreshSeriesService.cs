using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic.Commands;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource;

namespace NzbDrone.Core.Comic
{
    public class RefreshSeriesService : IExecute<RefreshSeriesCommand>
    {
        private readonly IProvideSeriesInfo _seriesInfo;
        private readonly IProvideExternalLinks _externalLinksProvider;
        private readonly ISeriesService _seriesService;
        private readonly IExternalLinkService _externalLinkService;
        private readonly IRefreshChapterService _refreshChapterService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IDiskScanService _diskScanService;
        private readonly ICheckIfSeriesShouldBeRefreshed _checkIfSeriesShouldBeRefreshed;
        private readonly IConfigService _configService;
        private readonly ICommandResultReporter _commandResultReporter;
        private readonly IComicTagService _comicTagService;
        private readonly IMediaFileService _mediaFileService;
        private readonly Logger _logger;

        public RefreshSeriesService(IProvideSeriesInfo seriesInfo,
                                    IProvideExternalLinks externalLinksProvider,
                                    ISeriesService seriesService,
                                    IExternalLinkService externalLinkService,
                                    IRefreshChapterService refreshChapterService,
                                    IEventAggregator eventAggregator,
                                    IDiskScanService diskScanService,
                                    ICheckIfSeriesShouldBeRefreshed checkIfSeriesShouldBeRefreshed,
                                    IConfigService configService,
                                    ICommandResultReporter commandResultReporter,
                                    IComicTagService comicTagService,
                                    IMediaFileService mediaFileService,
                                    Logger logger)
        {
            _seriesInfo = seriesInfo;
            _externalLinksProvider = externalLinksProvider;
            _seriesService = seriesService;
            _externalLinkService = externalLinkService;
            _refreshChapterService = refreshChapterService;
            _eventAggregator = eventAggregator;
            _diskScanService = diskScanService;
            _checkIfSeriesShouldBeRefreshed = checkIfSeriesShouldBeRefreshed;
            _configService = configService;
            _commandResultReporter = commandResultReporter;
            _comicTagService = comicTagService;
            _mediaFileService = mediaFileService;
            _logger = logger;
        }

        private Series RefreshSeriesInfo(int seriesId)
        {
            // Get the series before updating, that way any changes made to the series after the refresh started,
            // but before this series was refreshed won't be lost.
            var series = _seriesService.GetSeries(seriesId);

            _logger.ProgressInfo("Updating {0}", series.Title);

            Series seriesInfo;
            List<Chapter> chapters;

            try
            {
                var tuple = _seriesInfo.GetSeriesInfo(series.BakaId);
                seriesInfo = tuple.Item1;
                chapters = tuple.Item2;
            }
            catch (SeriesNotFoundException)
            {
                if (series.Status != SeriesStatusType.Deleted)
                {
                    series.Status = SeriesStatusType.Deleted;
                    _seriesService.UpdateSeries(series, publishUpdatedEvent: false);
                    _logger.Debug("Series marked as deleted on baka for {0}", series.Title);
                    _eventAggregator.PublishEvent(new SeriesUpdatedEvent(series));
                }

                throw;
            }

            if (series.BakaId != seriesInfo.BakaId)
            {
                _logger.Warn("Series '{0}' (bakaid {1}) was replaced with '{2}' (bakaid {3}), because the original was a duplicate.", series.Title, series.BakaId, seriesInfo.Title, seriesInfo.BakaId);
                series.BakaId = seriesInfo.BakaId;
            }

            series.Title = seriesInfo.Title;
            series.Year = seriesInfo.Year;
            series.TitleSlug = seriesInfo.TitleSlug;
            series.ReleaseSchedule = seriesInfo.ReleaseSchedule;
            series.Overview = seriesInfo.Overview;
            series.OriginalLanguage = seriesInfo.OriginalLanguage;
            series.Status = seriesInfo.Status;
            series.SeriesType = seriesInfo.SeriesType;
            series.CleanTitle = seriesInfo.CleanTitle;
            series.SortTitle = seriesInfo.SortTitle;
            series.LastInfoSync = DateTime.UtcNow;
            series.PagesPerChapter = seriesInfo.PagesPerChapter;
            series.Images = seriesInfo.Images;
            series.Publishers = seriesInfo.Publishers;
            series.FirstReleased = seriesInfo.FirstReleased;
            series.LastReleased = seriesInfo.LastReleased;
            series.Ratings = seriesInfo.Ratings;
            series.Creators = seriesInfo.Creators;
            series.Genres = seriesInfo.Genres;
            series.ContentRating = seriesInfo.ContentRating;
            series.OriginalCountry = seriesInfo.OriginalCountry;

            try
            {
                series.Path = new DirectoryInfo(series.Path).FullName;
                series.Path = series.Path.GetActualCasing();
            }
            catch (Exception e)
            {
                _logger.Warn(e, "Couldn't update series path for " + series.Path);
            }

            series.Volumes = UpdateVolumes(series, seriesInfo);

            _seriesService.UpdateSeries(series, publishUpdatedEvent: false);

            // External links are already included in the GetSeriesInfo response from Gutter API.
            // However, they're not currently mapped in MapSeries, so we fetch them separately.
            // TODO: Map external links in GutterProxy.MapSeries to avoid this duplicate API call.
            var externalLinks = _externalLinksProvider.GetExternalLinks(series.BakaId);
            _externalLinkService.SyncExternalLinksForSeries(series.Id, externalLinks);

            _refreshChapterService.RefreshChapterInfo(series, chapters);

            _logger.Debug("Finished series refresh for {0}", series.Title);
            _eventAggregator.PublishEvent(new SeriesUpdatedEvent(series));

            return series;
        }

        private List<Volume> UpdateVolumes(Series series, Series seriesInfo)
        {
            var volumes = seriesInfo.Volumes.DistinctBy(s => s.VolumeNumber).ToList();

            foreach (var volume in volumes)
            {
                var existingVolume = series.Volumes.FirstOrDefault(s => s.VolumeNumber == volume.VolumeNumber);

                if (existingVolume == null)
                {
                    if (volume.VolumeNumber == 0)
                    {
                        _logger.Debug("Ignoring volume 0 for series [{0}] {1} by default", series.BakaId, series.Title);
                        volume.Monitored = false;
                        continue;
                    }

                    var monitorNewVolumes = series.MonitorNewItems == NewItemMonitorTypes.All;

                    _logger.Debug("New volume ({0}) for series: [{1}] {2}, setting monitored to {3}", volume.VolumeNumber, series.BakaId, series.Title, monitorNewVolumes.ToString().ToLowerInvariant());
                    volume.Monitored = monitorNewVolumes;
                }
                else
                {
                    volume.Monitored = existingVolume.Monitored;
                }
            }

            return volumes;
        }

        private void RescanSeries(Series series, bool isNew, CommandTrigger trigger)
        {
            var rescanAfterRefresh = _configService.RescanAfterRefresh;

            if (isNew)
            {
                _logger.Trace("Forcing rescan of {0}. Reason: New series", series);
            }
            else if (rescanAfterRefresh == RescanAfterRefreshType.Never)
            {
                _logger.Trace("Skipping rescan of {0}. Reason: never rescan after refresh", series);
                _eventAggregator.PublishEvent(new SeriesScanSkippedEvent(series, SeriesScanSkippedReason.NeverRescanAfterRefresh));

                return;
            }
            else if (rescanAfterRefresh == RescanAfterRefreshType.AfterManual && trigger != CommandTrigger.Manual)
            {
                _logger.Trace("Skipping rescan of {0}. Reason: not after automatic scans", series);
                _eventAggregator.PublishEvent(new SeriesScanSkippedEvent(series, SeriesScanSkippedReason.RescanAfterManualRefreshOnly));

                return;
            }

            try
            {
                _diskScanService.Scan(series);
            }
            catch (Exception e)
            {
                _logger.Error(e, "Couldn't rescan series {0}", series);
            }
        }

        private void UpdateTags(Series series)
        {
            var tagsUpdated = _seriesService.UpdateAutoTaggingTags(series);

            if (tagsUpdated)
            {
                _seriesService.UpdateSeries(series);
            }
        }

        private void SyncFileTags(Series series)
        {
            if (_configService.WriteComicTags != WriteComicTagsType.Sync)
            {
                return;
            }

            _logger.Debug("Syncing file tags for series: {0}", series.Title);
            var chapterFiles = _mediaFileService.GetFilesBySeries(series.Id);

            if (chapterFiles.Any())
            {
                _comicTagService.SyncTags(chapterFiles);
            }
        }

        public void Execute(RefreshSeriesCommand message)
        {
            var trigger = message.Trigger;
            var isNew = message.IsNewSeries;
            _eventAggregator.PublishEvent(new SeriesRefreshStartingEvent(trigger == CommandTrigger.Manual));

            if (message.SeriesIds.Any())
            {
                foreach (var seriesId in message.SeriesIds)
                {
                    var series = _seriesService.GetSeries(seriesId);

                    try
                    {
                        series = RefreshSeriesInfo(seriesId);
                        UpdateTags(series);
                        RescanSeries(series, isNew, trigger);
                        SyncFileTags(series);
                    }
                    catch (SeriesNotFoundException)
                    {
                        _logger.Error("Series '{0}' (bakaid {1}) was not found, it may have been removed from TheBAKA.", series.Title, series.BakaId);

                        // Mark the result as indeterminate so it's not marked as a full success,
                        // but we can still process other series if needed.
                        _commandResultReporter.Report(CommandResult.Indeterminate);
                    }
                    catch (Exception e)
                    {
                        _logger.Error(e, "Couldn't refresh info for {0}", series);
                        UpdateTags(series);
                        RescanSeries(series, isNew, trigger);
                        SyncFileTags(series);

                        // Mark the result as indeterminate so it's not marked as a full success,
                        // but we can still process other series if needed.
                        _commandResultReporter.Report(CommandResult.Indeterminate);
                    }
                }
            }
            else
            {
                var allSeries = _seriesService.GetAllSeries().OrderBy(c => c.SortTitle).ToList();

                foreach (var series in allSeries)
                {
                    var seriesLocal = series;
                    if (trigger == CommandTrigger.Manual || _checkIfSeriesShouldBeRefreshed.ShouldRefresh(seriesLocal))
                    {
                        try
                        {
                            seriesLocal = RefreshSeriesInfo(seriesLocal.Id);
                        }
                        catch (SeriesNotFoundException)
                        {
                            _logger.Error("Series '{0}' (bakaid {1}) was not found, it may have been removed from TheBAKA.", seriesLocal.Title, seriesLocal.BakaId);
                            continue;
                        }
                        catch (Exception e)
                        {
                            _logger.Error(e, "Couldn't refresh info for {0}", seriesLocal);
                        }

                        UpdateTags(series);
                        RescanSeries(seriesLocal, false, trigger);
                        SyncFileTags(seriesLocal);
                    }
                    else
                    {
                        _logger.Info("Skipping refresh of series: {0}", seriesLocal.Title);
                        UpdateTags(series);
                        RescanSeries(seriesLocal, false, trigger);
                    }
                }
            }

            _eventAggregator.PublishEvent(new SeriesRefreshCompleteEvent());
        }
    }
}
