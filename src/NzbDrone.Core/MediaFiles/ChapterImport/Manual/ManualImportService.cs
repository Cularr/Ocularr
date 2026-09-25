using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Manual
{
    public interface IManualImportService
    {
        List<ManualImportItem> GetMediaFiles(int seriesId, int? volumeNumber);
        List<ManualImportItem> GetMediaFiles(string path, string downloadId, int? seriesId, bool filterExistingFiles);
        ManualImportItem ReprocessItem(string path, string downloadId, int seriesId, int? volumeNumber, List<int> chapterIds, string releaseGroup, QualityModel quality, List<Language> languages, int indexerFlags, ReleaseType releaseType);
    }

    public class ManualImportService : IExecute<ManualImportCommand>, IManualImportService
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IParsingService _parsingService;
        private readonly IDiskScanService _diskScanService;
        private readonly IMakeImportDecision _importDecisionMaker;
        private readonly ISeriesService _seriesService;
        private readonly IChapterService _chapterService;
        private readonly IImportApprovedChapters _importApprovedChapters;
        private readonly IAggregationService _aggregationService;
        private readonly ITrackedDownloadService _trackedDownloadService;
        private readonly IDownloadedChaptersImportService _downloadedChaptersImportService;
        private readonly IMediaFileService _mediaFileService;
        private readonly ICustomFormatCalculationService _formatCalculator;
        private readonly ILocalChapterCustomFormatCalculationService _localChapterFormatCalculator;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public ManualImportService(IDiskProvider diskProvider,
                                   IParsingService parsingService,
                                   IDiskScanService diskScanService,
                                   IMakeImportDecision importDecisionMaker,
                                   ISeriesService seriesService,
                                   IChapterService chapterService,
                                   IAggregationService aggregationService,
                                   IImportApprovedChapters importApprovedChapters,
                                   ITrackedDownloadService trackedDownloadService,
                                   IDownloadedChaptersImportService downloadedChaptersImportService,
                                   IMediaFileService mediaFileService,
                                   ILocalChapterCustomFormatCalculationService localChapterFormatCalculator,
                                   ICustomFormatCalculationService formatCalculator,
                                   IEventAggregator eventAggregator,
                                   Logger logger)
        {
            _diskProvider = diskProvider;
            _parsingService = parsingService;
            _diskScanService = diskScanService;
            _importDecisionMaker = importDecisionMaker;
            _seriesService = seriesService;
            _chapterService = chapterService;
            _aggregationService = aggregationService;
            _importApprovedChapters = importApprovedChapters;
            _trackedDownloadService = trackedDownloadService;
            _downloadedChaptersImportService = downloadedChaptersImportService;
            _mediaFileService = mediaFileService;
            _localChapterFormatCalculator = localChapterFormatCalculator;
            _formatCalculator = formatCalculator;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public List<ManualImportItem> GetMediaFiles(int seriesId, int? volumeNumber)
        {
            var series = _seriesService.GetSeries(seriesId);
            var directoryInfo = new DirectoryInfo(series.Path);
            var seriesFiles = volumeNumber.HasValue ? _mediaFileService.GetFilesByVolume(seriesId, volumeNumber.Value) : _mediaFileService.GetFilesBySeries(seriesId);
            var chapters = _chapterService.GetChapterBySeries(series.Id);

            var items = seriesFiles.Select(chapterFile => MapItem(chapterFile, series, directoryInfo.Name, chapters)).ToList();

            if (!volumeNumber.HasValue)
            {
                var mediaFiles = _diskScanService.FilterPaths(series.Path, _diskScanService.GetVideoFiles(series.Path)).ToList();
                var unmappedFiles = MediaFileService.FilterExistingFiles(mediaFiles, seriesFiles, series);

                items.AddRange(unmappedFiles.Select(file =>
                    new ManualImportItem
                    {
                        Path = Path.Combine(series.Path, file),
                        FolderName = directoryInfo.Name,
                        RelativePath = series.Path.GetRelativePath(file),
                        Name = Path.GetFileNameWithoutExtension(file),
                        Series = series,
                        VolumeNumber = null,
                        Chapters = new List<Chapter>(),
                        ReleaseGroup = string.Empty,
                        Quality = new QualityModel(Quality.Unknown),
                        Languages = new List<Language> { Language.Unknown },
                        Size = _diskProvider.GetFileSize(file),
                        Rejections = Enumerable.Empty<ImportRejection>()
                    }));
            }

            return items;
        }

        public List<ManualImportItem> GetMediaFiles(string path, string downloadId, int? seriesId, bool filterExistingFiles)
        {
            if (downloadId.IsNotNullOrWhiteSpace())
            {
                var trackedDownload = _trackedDownloadService.Find(downloadId);

                if (trackedDownload == null)
                {
                    return new List<ManualImportItem>();
                }

                path = trackedDownload.ImportItem.OutputPath.FullPath;
            }

            if (!_diskProvider.FolderExists(path))
            {
                if (!_diskProvider.FileExists(path))
                {
                    return new List<ManualImportItem>();
                }

                var rootFolder = Path.GetDirectoryName(path);
                return new List<ManualImportItem> { ProcessFile(rootFolder, rootFolder, path, downloadId) };
            }

            return ProcessFolder(path, path, downloadId, seriesId, filterExistingFiles);
        }

        public ManualImportItem ReprocessItem(string path, string downloadId, int seriesId, int? volumeNumber, List<int> chapterIds, string releaseGroup, QualityModel quality, List<Language> languages, int indexerFlags, ReleaseType releaseType)
        {
            var rootFolder = Path.GetDirectoryName(path);
            var series = _seriesService.GetSeries(seriesId);

            var languageParse = LanguageParser.ParseLanguages(path);

            if (languageParse.Count <= 1 && languageParse.First() == Language.Unknown && series != null)
            {
                languageParse = new List<Language> { series.OriginalLanguage };
                _logger.Debug("Language couldn't be parsed from release, falling back to series original language: {0}", series.OriginalLanguage.Name);
            }

            if (chapterIds.Any())
            {
                var downloadClientItem = GetTrackedDownload(downloadId)?.DownloadItem;
                var chapters = _chapterService.GetChapters(chapterIds);
                var finalReleaseGroup = releaseGroup.IsNullOrWhiteSpace()
                    ? Parser.ReleaseGroupParser.ParseReleaseGroup(path)
                    : releaseGroup;
                var finalQuality = quality.Quality == Quality.Unknown ? QualityParser.ParseQuality(path) : quality;
                var finalLanguages =
                    languages?.Count <= 1 && (languages?.SingleOrDefault() ?? Language.Unknown) == Language.Unknown
                        ? languageParse
                        : languages;

                var localChapter = new LocalChapter();
                localChapter.Series = series;
                localChapter.Chapters = chapters;
                localChapter.FileChapterInfo = Parser.Parser.ParsePath(path);
                localChapter.DownloadClientChapterInfo = downloadClientItem == null ? null : Parser.Parser.ParseTitle(downloadClientItem.Title);
                localChapter.DownloadItem = downloadClientItem;
                localChapter.Path = path;
                localChapter.SceneSource = SceneSource(series, rootFolder);
                localChapter.ExistingFile = series.Path.IsParentPath(path);
                localChapter.Size = _diskProvider.GetFileSize(path);
                localChapter.ReleaseGroup = finalReleaseGroup;
                localChapter.Languages = finalLanguages;
                localChapter.Quality = finalQuality;
                localChapter.IndexerFlags = (IndexerFlags)indexerFlags;
                localChapter.ReleaseType = releaseType;

                _localChapterFormatCalculator.UpdateChapterCustomFormats(localChapter);

                // Augment chapter file so imported files have all additional information an automatic import would
                localChapter = _aggregationService.Augment(localChapter, downloadClientItem);

                // Reapply the user-chosen values.
                localChapter.Series = series;
                localChapter.Chapters = chapters;
                localChapter.ReleaseGroup = finalReleaseGroup;
                localChapter.Quality = finalQuality;
                localChapter.Languages = finalLanguages;
                localChapter.IndexerFlags = (IndexerFlags)indexerFlags;
                localChapter.ReleaseType = releaseType;

                return MapItem(_importDecisionMaker.GetDecision(localChapter, downloadClientItem), rootFolder, downloadId, null);
            }

            // This case will happen if the user selected a volume, but didn't select the chapters in the volume then changed the language or quality.
            // Instead of overriding their volume selection let it persist and reject it with an appropriate error.

            if (volumeNumber.HasValue)
            {
                var downloadClientItem = GetTrackedDownload(downloadId)?.DownloadItem;

                var localChapter = new LocalChapter
                {
                    Series = series,
                    Chapters = new List<Chapter>(),
                    FileChapterInfo = Parser.Parser.ParsePath(path),
                    DownloadClientChapterInfo = downloadClientItem == null
                        ? null
                        : Parser.Parser.ParseTitle(downloadClientItem.Title),
                    DownloadItem = downloadClientItem,
                    Path = path,
                    SceneSource = SceneSource(series, rootFolder),
                    ExistingFile = series.Path.IsParentPath(path),
                    Size = _diskProvider.GetFileSize(path),
                    ReleaseGroup = releaseGroup.IsNullOrWhiteSpace() ? Parser.ReleaseGroupParser.ParseReleaseGroup(path) : releaseGroup,
                    Languages = languages?.Count <= 1 && (languages?.SingleOrDefault() ?? Language.Unknown) == Language.Unknown ? LanguageParser.ParseLanguages(path) : languages,
                    Quality = quality.Quality == Quality.Unknown ? QualityParser.ParseQuality(path) : quality,
                    IndexerFlags = (IndexerFlags)indexerFlags,
                    ReleaseType = releaseType
                };

                return MapItem(new ImportDecision(localChapter, new ImportRejection(ImportRejectionReason.NoChapters, "Chapters not selected")), rootFolder, downloadId, null);
            }

            return ProcessFile(rootFolder, rootFolder, path, downloadId, series);
        }

        private List<ManualImportItem> ProcessFolder(string rootFolder, string baseFolder, string downloadId, int? seriesId, bool filterExistingFiles)
        {
            DownloadClientItem downloadClientItem = null;
            Series series = null;

            var directoryInfo = new DirectoryInfo(baseFolder);

            if (seriesId.HasValue)
            {
                series = _seriesService.GetSeries(seriesId.Value);
            }
            else
            {
                try
                {
                    series = _parsingService.GetSeries(directoryInfo.Name);
                }
                catch (MultipleSeriesFoundException e)
                {
                    _logger.Warn(e, "Unable to find series from title");
                }
            }

            if (downloadId.IsNotNullOrWhiteSpace())
            {
                var trackedDownload = _trackedDownloadService.Find(downloadId);
                downloadClientItem = trackedDownload.DownloadItem;

                if (series == null)
                {
                    series = trackedDownload.RemoteChapter?.Series;
                }
            }

            if (series == null)
            {
                // Filter paths based on the rootFolder, so files in subfolders that should be ignored are ignored.
                // It will lead to some extra directories being checked for files, but it saves the processing of them and is cleaner than
                // teaching FilterPaths to know whether it's processing a file or a folder and changing it's filtering based on that.

                // If the series is unknown for the directory and there are more than 100 files in the folder don't process the items before returning.
                var files = _diskScanService.FilterPaths(rootFolder, _diskScanService.GetVideoFiles(baseFolder, false));

                if (files.Count > 100)
                {
                    _logger.Warn("Unable to determine series from folder name and found more than 100 files. Skipping parsing");
                    return ProcessDownloadDirectory(rootFolder, files);
                }

                var subfolders = _diskScanService.FilterPaths(rootFolder, _diskProvider.GetDirectories(baseFolder));

                var processedFiles = files.Select(file => ProcessFile(rootFolder, baseFolder, file, downloadId));
                var processedFolders = subfolders.SelectMany(subfolder => ProcessFolder(rootFolder, subfolder, downloadId, null, filterExistingFiles));

                return processedFiles.Concat(processedFolders).Where(i => i != null).ToList();
            }

            var downloadClientItemInfo = downloadClientItem == null ? null : Parser.Parser.ParseTitle(downloadClientItem.Title);
            var folderInfo = Parser.Parser.ParseTitle(directoryInfo.Name);
            var seriesFiles = _diskScanService.FilterPaths(rootFolder, _diskScanService.GetVideoFiles(baseFolder).ToList());
            var decisions = _importDecisionMaker.GetImportDecisions(seriesFiles, series, downloadClientItem, downloadClientItemInfo, folderInfo, SceneSource(series, baseFolder), filterExistingFiles);

            return decisions.Select(decision => MapItem(decision, rootFolder, downloadId, directoryInfo.Name)).ToList();
        }

        private ManualImportItem ProcessFile(string rootFolder, string baseFolder, string file, string downloadId, Series series = null)
        {
            try
            {
                var trackedDownload = GetTrackedDownload(downloadId);
                var relativeFile = baseFolder.GetRelativePath(file);

                if (series == null)
                {
                    series = _parsingService.GetSeries(relativeFile.Split('\\', '/')[0]);
                }

                if (series == null)
                {
                    series = _parsingService.GetSeries(relativeFile);
                }

                if (trackedDownload != null && series == null)
                {
                    series = trackedDownload?.RemoteChapter?.Series;
                }

                if (series == null)
                {
                    var relativeParseInfo = Parser.Parser.ParsePath(relativeFile);

                    if (relativeParseInfo != null)
                    {
                        series = _seriesService.FindByTitle(relativeParseInfo.SeriesTitle);
                    }
                }

                if (series == null)
                {
                    var localChapter = new LocalChapter();
                    localChapter.Path = file;
                    localChapter.ReleaseGroup = Parser.ReleaseGroupParser.ParseReleaseGroup(file);
                    localChapter.Quality = QualityParser.ParseQuality(file);
                    localChapter.Languages = LanguageParser.ParseLanguages(file);
                    localChapter.Size = _diskProvider.GetFileSize(file);

                    return MapItem(new ImportDecision(localChapter,
                        new ImportRejection(ImportRejectionReason.UnknownSeries, "Unknown Series")),
                        rootFolder,
                        downloadId,
                        null);
                }

                var downloadClientItemInfo = trackedDownload?.DownloadItem == null ? null : Parser.Parser.ParseTitle(trackedDownload.DownloadItem.Title);

                var importDecisions = _importDecisionMaker.GetImportDecisions(new List<string> { file },
                    series,
                    trackedDownload?.DownloadItem,
                    downloadClientItemInfo,
                    null,
                    SceneSource(series, baseFolder));

                if (importDecisions.Any())
                {
                    return MapItem(importDecisions.First(), rootFolder, downloadId, null);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to process file: {0}", file);
            }

            return new ManualImportItem
            {
                DownloadId = downloadId,
                Path = file,
                RelativePath = rootFolder.GetRelativePath(file),
                Name = Path.GetFileNameWithoutExtension(file),
                Size = _diskProvider.GetFileSize(file),
                Rejections = new List<ImportRejection>()
            };
        }

        private List<ManualImportItem> ProcessDownloadDirectory(string rootFolder, List<string> videoFiles)
        {
            var items = new List<ManualImportItem>();

            foreach (var file in videoFiles)
            {
                var localChapter = new LocalChapter();
                localChapter.Path = file;
                localChapter.Quality = new QualityModel(Quality.Unknown);
                localChapter.Languages = new List<Language> { Language.Unknown };
                localChapter.Size = _diskProvider.GetFileSize(file);

                items.Add(MapItem(new ImportDecision(localChapter), rootFolder, null, null));
            }

            return items;
        }

        private bool SceneSource(Series series, string folder)
        {
            return !(series.Path.PathEquals(folder) || series.Path.IsParentPath(folder));
        }

        private TrackedDownload GetTrackedDownload(string downloadId)
        {
            if (downloadId.IsNotNullOrWhiteSpace())
            {
                var trackedDownload = _trackedDownloadService.Find(downloadId);

                return trackedDownload;
            }

            return null;
        }

        private ManualImportItem MapItem(ImportDecision decision, string rootFolder, string downloadId, string folderName)
        {
            var item = new ManualImportItem();

            item.Path = decision.LocalChapter.Path;
            item.FolderName = folderName;
            item.RelativePath = rootFolder.GetRelativePath(decision.LocalChapter.Path);
            item.Name = Path.GetFileNameWithoutExtension(decision.LocalChapter.Path);
            item.DownloadId = downloadId;

            if (decision.LocalChapter.Chapters.Any() && decision.LocalChapter.Chapters.Select(c => c.VolumeNumber).Distinct().Count() == 1)
            {
                var volumes = decision.LocalChapter.Chapters.Select(c => c.VolumeNumber).Distinct().ToList();

                if (volumes.Empty())
                {
                    _logger.Warn("Expected one volume, but found none for: {0}", decision.LocalChapter.Path);
                }
                else if (volumes.Count > 1)
                {
                    _logger.Warn("Expected one volume, but found {0} ({1}) for: {2}", volumes.Count, string.Join(", ", volumes), decision.LocalChapter.Path);
                }
                else
                {
                    item.VolumeNumber = decision.LocalChapter.VolumeNumber;
                    item.Chapters = decision.LocalChapter.Chapters;
                }
            }

            item.ReleaseGroup = decision.LocalChapter.ReleaseGroup;
            item.Quality = decision.LocalChapter.Quality;
            item.Languages = decision.LocalChapter.Languages;
            item.Size = _diskProvider.GetFileSize(decision.LocalChapter.Path);
            item.Rejections = decision.Rejections;
            item.IndexerFlags = (int)decision.LocalChapter.IndexerFlags;
            item.ReleaseType = decision.LocalChapter.ReleaseType;

            if (decision.LocalChapter.Series != null)
            {
                item.Series = decision.LocalChapter.Series;

                if (item.VolumeNumber.HasValue)
                {
                    item.CustomFormats = _localChapterFormatCalculator.ParseChapterCustomFormats(decision.LocalChapter);
                    item.CustomFormatScore = item.Series.QualityProfile?.Value.CalculateCustomFormatScore(item.CustomFormats) ?? 0;
                }
            }

            return item;
        }

        private ManualImportItem MapItem(ChapterFile chapterFile, Series series, string folderName, List<Chapter> chapters)
        {
            var item = new ManualImportItem();

            item.Path = Path.Combine(series.Path, chapterFile.RelativePath);
            item.FolderName = folderName;
            item.RelativePath = chapterFile.RelativePath;
            item.Name = Path.GetFileNameWithoutExtension(chapterFile.Path);
            item.Series = series;
            item.VolumeNumber = chapterFile.VolumeNumber;
            item.Chapters = chapters.Where(e => e.ChapterFileId == chapterFile.Id).ToList();
            item.ReleaseGroup = chapterFile.ReleaseGroup;
            item.Quality = chapterFile.Quality;
            item.Languages = chapterFile.Languages;
            item.IndexerFlags = (int)chapterFile.IndexerFlags;
            item.ReleaseType = chapterFile.ReleaseType;
            item.Size = _diskProvider.GetFileSize(item.Path);
            item.Rejections = Enumerable.Empty<ImportRejection>();
            item.ChapterFileId = chapterFile.Id;
            item.CustomFormats = _formatCalculator.ParseCustomFormat(chapterFile, series);

            return item;
        }

        public void Execute(ManualImportCommand message)
        {
            _logger.ProgressTrace("Manually importing {0} files using mode {1}", message.Files.Count, message.ImportMode);

            var imported = new List<ImportResult>();
            var importedTrackedDownload = new List<ManuallyImportedFile>();
            var importedUntrackedDownload = new List<ImportResult>();

            for (var i = 0; i < message.Files.Count; i++)
            {
                _logger.ProgressTrace("Processing file {0} of {1}", i + 1, message.Files.Count);

                var file = message.Files[i];
                var series = _seriesService.GetSeries(file.SeriesId);
                var chapters = _chapterService.GetChapters(file.ChapterIds);
                var fileChapterInfo = Parser.Parser.ParsePath(file.Path) ?? new ParsedChapterInfo();
                var existingFile = series.Path.IsParentPath(file.Path);

                TrackedDownload trackedDownload = null;

                var localChapter = new LocalChapter
                {
                    ExistingFile = existingFile,
                    Chapters = chapters,
                    FileChapterInfo = fileChapterInfo,
                    Path = file.Path,
                    ReleaseGroup = file.ReleaseGroup,
                    Quality = file.Quality,
                    Languages = file.Languages,
                    IndexerFlags = (IndexerFlags)file.IndexerFlags,
                    ReleaseType = file.ReleaseType,
                    Series = series,
                    Size = 0
                };

                if (file.DownloadId.IsNotNullOrWhiteSpace())
                {
                    trackedDownload = _trackedDownloadService.Find(file.DownloadId);
                    localChapter.DownloadClientChapterInfo = trackedDownload?.RemoteChapter?.ParsedChapterInfo;
                    localChapter.DownloadItem = trackedDownload?.DownloadItem;
                }

                if (file.FolderName.IsNotNullOrWhiteSpace())
                {
                    localChapter.FolderChapterInfo = Parser.Parser.ParseTitle(file.FolderName);
                    localChapter.SceneSource = !existingFile;
                }

                // Augment chapter file so imported files have all additional information an automatic import would
                localChapter = _aggregationService.Augment(localChapter, trackedDownload?.DownloadItem);

                // Apply the user-chosen values.
                localChapter.Series = series;
                localChapter.Chapters = chapters;
                localChapter.ReleaseGroup = file.ReleaseGroup;
                localChapter.Quality = file.Quality;
                localChapter.IndexerFlags = (IndexerFlags)file.IndexerFlags;
                localChapter.ReleaseType = file.ReleaseType;

                if (file.Languages is { Count: > 0 } && file.Languages.All(l => l is not null && l.IsValid()))
                {
                    localChapter.Languages = file.Languages;
                }

                _localChapterFormatCalculator.UpdateChapterCustomFormats(localChapter);

                // TODO: Cleanup non-tracked downloads

                var importDecision = new ImportDecision(localChapter);

                if (trackedDownload == null)
                {
                    var importResult = _importApprovedChapters.Import(new List<ImportDecision> { importDecision }, !existingFile, null, message.ImportMode);

                    imported.AddRange(importResult);
                    importedUntrackedDownload.AddRange(importResult);
                }
                else
                {
                    var importResult = _importApprovedChapters.Import(new List<ImportDecision> { importDecision }, true, trackedDownload.DownloadItem, message.ImportMode).First();

                    imported.Add(importResult);

                    importedTrackedDownload.Add(new ManuallyImportedFile
                    {
                        TrackedDownload = trackedDownload,
                        ImportResult = importResult
                    });
                }
            }

            if (imported.Any())
            {
                _logger.ProgressTrace("Manually imported {0} files", imported.Count);
            }

            var untrackedImports = importedUntrackedDownload.Where(i => i.Result == ImportResultType.Imported).ToList();

            if (untrackedImports.Any())
            {
                foreach (var groupedUntrackedImport in untrackedImports.GroupBy(i => new { i.ChapterFile.SeriesId, i.ChapterFile.VolumeNumber }))
                {
                    var localChapters = groupedUntrackedImport.Select(u => u.ImportDecision.LocalChapter).ToList();
                    var chapterFiles = groupedUntrackedImport.Select(u => u.ChapterFile).ToList();
                    var localChapter = localChapters.First();
                    var series = localChapter.Series;
                    var sourcePath = localChapters.Select(l => l.Path).ToList().GetLongestCommonPath();
                    var chapters = localChapters.SelectMany(l => l.Chapters).ToList();
                    var parsedChapterInfo = localChapter.FolderChapterInfo ?? localChapter.FileChapterInfo;

                    _eventAggregator.PublishEvent(new UntrackedDownloadCompletedEvent(series, chapters, chapterFiles, parsedChapterInfo, sourcePath));
                }
            }

            foreach (var groupedTrackedDownload in importedTrackedDownload.GroupBy(i => i.TrackedDownload.DownloadItem.DownloadId).ToList())
            {
                var trackedDownload = groupedTrackedDownload.First().TrackedDownload;
                var importedSeries = imported.First().ImportDecision.LocalChapter.Series;
                var outputPath = trackedDownload.ImportItem.OutputPath.FullPath;

                if (_diskProvider.FolderExists(outputPath))
                {
                    if (_downloadedChaptersImportService.ShouldDeleteFolder(
                            new DirectoryInfo(outputPath), importedSeries) &&
                        trackedDownload.DownloadItem.CanMoveFiles)
                    {
                        _diskProvider.DeleteFolder(outputPath, true);
                    }
                }

                var importedResults = groupedTrackedDownload.Select(c => c.ImportResult)
                    .Where(c => c.Result == ImportResultType.Imported)
                    .ToList();

                var allChaptersImported = importedResults
                                                                .SelectMany(c => c.ImportDecision.LocalChapter.Chapters).Count() >=
                                                                    Math.Max(1, trackedDownload.RemoteChapter?.Chapters?.Count ?? 1);

                if (allChaptersImported)
                {
                    var chapterFiles = importedResults.Select(i => i.ChapterFile).ToList();

                    trackedDownload.State = TrackedDownloadState.Imported;
                    _eventAggregator.PublishEvent(new DownloadCompletedEvent(trackedDownload, importedSeries.Id, chapterFiles, importedResults.First().ImportDecision.LocalChapter.Release));
                }
            }
        }
    }
}
