using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Comic.Commands;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Comic
{
    public class RefreshSeriesService : IExecute<RefreshSeriesCommand>
    {
        private readonly IProvideSeriesInfo _seriesInfo;
        private readonly ISeriesService _seriesService;
        private readonly ISeriesTranslationService _seriesTranslationService;
        private readonly ISeriesExternalLinkService _seriesExternalLinkService;
        private readonly IWorkExternalLinkService _workExternalLinkService;
        private readonly IRefreshWorkService _refreshWorkService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IDiskScanService _diskScanService;
        private readonly IUnsortedFolderScanner _unsortedFolderScanner;
        private readonly IRootFolderService _rootFolderService;
        private readonly ICheckIfSeriesShouldBeRefreshed _checkIfSeriesShouldBeRefreshed;
        private readonly IConfigService _configService;
        private readonly ICommandResultReporter _commandResultReporter;
        private readonly IComicTagService _comicTagService;
        private readonly IComicTagTitleService _comicTagTitleService;
        private readonly IWorkService _workService;
        private readonly IAlternativeTitleService _alternativeTitleService;
        private readonly Logger _logger;

        public RefreshSeriesService(IProvideSeriesInfo seriesInfo,
                                    ISeriesService seriesService,
                                    ISeriesTranslationService seriesTranslationService,
                                    ISeriesExternalLinkService seriesExternalLinkService,
                                    IWorkExternalLinkService workExternalLinkService,
                                    IRefreshWorkService refreshWorkService,
                                    IEventAggregator eventAggregator,
                                    IDiskScanService diskScanService,
                                    ICheckIfSeriesShouldBeRefreshed checkIfSeriesShouldBeRefreshed,
                                    IConfigService configService,
                                    ICommandResultReporter commandResultReporter,
                                    IComicTagService comicTagService,
                                    IComicTagTitleService comicTagTitleService,
                                    IWorkService workService,
                                    IAlternativeTitleService alternativeTitleService,
                                    IUnsortedFolderScanner unsortedFolderScanner,
                                    IRootFolderService rootFolderService,
                                    Logger logger)
        {
            _seriesInfo = seriesInfo;
            _seriesService = seriesService;
            _seriesTranslationService = seriesTranslationService;
            _seriesExternalLinkService = seriesExternalLinkService;
            _workExternalLinkService = workExternalLinkService;
            _refreshWorkService = refreshWorkService;
            _eventAggregator = eventAggregator;
            _diskScanService = diskScanService;
            _unsortedFolderScanner = unsortedFolderScanner;
            _rootFolderService = rootFolderService;
            _checkIfSeriesShouldBeRefreshed = checkIfSeriesShouldBeRefreshed;
            _configService = configService;
            _commandResultReporter = commandResultReporter;
            _comicTagService = comicTagService;
            _comicTagTitleService = comicTagTitleService;
            _workService = workService;
            _alternativeTitleService = alternativeTitleService;
            _logger = logger;
        }

        private Series RefreshSeriesInfo(int seriesId)
        {
            // Get the series before updating, that way any changes made to the series after the refresh started,
            // but before this series was refreshed won't be lost.
            var series = _seriesService.GetSeries(seriesId);

            _logger.ProgressInfo("Updating {0}", series.Title);

            SeriesInfo info;

            try
            {
                info = _seriesInfo.GetSeriesInfo(series.ForeignSeriesId, series.Language);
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

            var seriesInfo = info.Series;
            var oldTagData = GetTagData(series, _seriesExternalLinkService.GetBySeriesId(series.Id), _comicTagTitleService.AlternativeNames(series));

            if (series.ForeignSeriesId != seriesInfo.ForeignSeriesId)
            {
                _logger.Warn("Series '{0}' (gutterid {1}) was replaced with '{2}' (gutterid {3}), because the original was a duplicate.", series.Title, series.ForeignSeriesId, seriesInfo.Title, seriesInfo.ForeignSeriesId);
                series.ForeignSeriesId = seriesInfo.ForeignSeriesId;
            }

            series.MainTitle = seriesInfo.MainTitle;
            series.MainOverview = seriesInfo.MainOverview;
            series.Year = seriesInfo.Year;
            series.TitleSlug = seriesInfo.TitleSlug;
            series.ReleaseSchedule = seriesInfo.ReleaseSchedule;
            series.OriginalLanguage = seriesInfo.OriginalLanguage;
            series.Status = seriesInfo.Status;
            series.SeriesType = seriesInfo.SeriesType;
            series.LastInfoSync = DateTime.UtcNow;
            series.PagesPerChapter = seriesInfo.PagesPerChapter;
            series.Images = seriesInfo.Images;
            series.Publishers = seriesInfo.Publishers;
            series.ChapterTerm = seriesInfo.ChapterTerm;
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

            series.Localize(info.Translations ?? _seriesTranslationService.GetTranslations(series.Id));

            var changedWorks = _refreshWorkService.RefreshWorks(series, info);
            _workExternalLinkService.SyncLinks(_workService.GetWorksBySeries(series.Id), info.Works ?? []);
            _alternativeTitleService.UpdateTitles(info.AlternativeTitles, series);

            if (info.Translations != null)
            {
                series.OriginalTitle = seriesInfo.OriginalTitle;
                series.CleanOriginalTitle = seriesInfo.CleanOriginalTitle;
                _seriesTranslationService.UpdateTranslations(series.Id, info.Translations);
            }

            _seriesService.UpdateSeries(series, publishUpdatedEvent: false);
            _seriesExternalLinkService.SyncExternalLinksForSeries(series.Id, info.ExternalLinks);

            if (GetTagData(series, info.ExternalLinks, _comicTagTitleService.AlternativeNames(series)) != oldTagData)
            {
                _logger.Debug("Forcing tag update due to series updates");
                changedWorks = _workService.GetWorksBySeries(series.Id).UnionBy(changedWorks, w => w.Id).ToList();
            }

            _comicTagService.SyncTags(changedWorks);

            _logger.Debug("Finished series refresh for {0}", series.Title);
            _eventAggregator.PublishEvent(new SeriesUpdatedEvent(series));

            return series;
        }

        private static string GetTagData(Series series, List<ExternalLink> links, List<ComicTagName> alternativeNames)
        {
            return new
            {
                series.Title,
                series.MainTitle,
                series.Year,
                series.Status,
                series.SeriesType,
                series.SelectedCollectionId,
                series.Overview,
                series.OriginalLanguage,
                series.Publishers,
                series.Creators,
                series.Genres,
                series.ContentRating,
                series.Ratings,
                Links = (links ?? []).Where(l => l.RelationshipType == RelationshipType.Source).Select(l => l.Url).Order(),
                AlternativeNames = alternativeNames
            }.ToJson();
        }

        private SeriesScanSkippedReason? GetRescanSkipReason(bool isNew, CommandTrigger trigger)
        {
            var rescanAfterRefresh = _configService.RescanAfterRefresh;

            if (isNew)
            {
                return null;
            }

            if (rescanAfterRefresh == RescanAfterRefreshType.Never)
            {
                return SeriesScanSkippedReason.NeverRescanAfterRefresh;
            }

            return rescanAfterRefresh == RescanAfterRefreshType.AfterManual && trigger != CommandTrigger.Manual ? SeriesScanSkippedReason.RescanAfterManualRefreshOnly : null;
        }

        private void RescanSeries(Series series, bool isNew, CommandTrigger trigger)
        {
            var skipReason = GetRescanSkipReason(isNew, trigger);

            if (isNew)
            {
                _logger.Trace("Forcing rescan of {0}. Reason: New series", series);
            }
            else if (skipReason.HasValue)
            {
                _logger.Trace("Skipping rescan of {0}. Reason: {1}", series, skipReason.Value);
                _eventAggregator.PublishEvent(new SeriesScanSkippedEvent(series, skipReason.Value));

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

                        if (isNew)
                        {
                            _unsortedFolderScanner.ScanRootFolder(_rootFolderService.GetBestRootFolderPath(series.Path));
                        }
                    }
                    catch (SeriesNotFoundException)
                    {
                        _logger.Error("Series '{0}' (gutterid {1}) was not found, it may have been removed from Gutter.", series.Title, series.ForeignSeriesId);

                        // Mark the result as indeterminate so it's not marked as a full success,
                        // but we can still process other series if needed.
                        _commandResultReporter.Report(CommandResult.Indeterminate);
                    }
                    catch (Exception e)
                    {
                        _logger.Error(e, "Couldn't refresh info for {0}", series);
                        UpdateTags(series);
                        RescanSeries(series, isNew, trigger);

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
                            _logger.Error("Series '{0}' (gutterid {1}) was not found, it may have been removed from Gutter.", seriesLocal.Title, seriesLocal.ForeignSeriesId);
                            continue;
                        }
                        catch (Exception e)
                        {
                            _logger.Error(e, "Couldn't refresh info for {0}", seriesLocal);
                        }

                        UpdateTags(seriesLocal);
                        RescanSeries(seriesLocal, false, trigger);
                    }
                    else
                    {
                        _logger.Info("Skipping refresh of series: {0}", seriesLocal.Title);
                        UpdateTags(seriesLocal);
                        RescanSeries(seriesLocal, false, trigger);
                    }
                }

                if (!GetRescanSkipReason(false, trigger).HasValue)
                {
                    _unsortedFolderScanner.ScanAll();
                }
            }

            _eventAggregator.PublishEvent(new SeriesRefreshCompleteEvent());
        }
    }
}
