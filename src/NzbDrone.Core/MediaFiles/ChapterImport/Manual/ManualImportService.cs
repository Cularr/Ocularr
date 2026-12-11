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
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Manual
{
    public interface IManualImportService
    {
        List<ManualImportItem> GetMediaFiles(int seriesId, int? volumeWorkId);
        List<ManualImportItem> GetYearMediaFiles(int seriesId, int year);
        List<ManualImportItem> GetMediaFiles(string path, string downloadId, int? seriesId, bool filterExistingFiles);
        ManualImportItem ReprocessItem(string path, string downloadId, int seriesId, int? volumeNumber, List<int> workIds, string releaseGroup, QualityModel quality, List<Language> languages, int indexerFlags, ReleaseType releaseType);
    }

    public class ManualImportService : IExecute<ManualImportCommand>, IManualImportService
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IDiskScanService _diskScanService;
        private readonly IMakeImportDecision _importDecisionMaker;
        private readonly ISeriesService _seriesService;
        private readonly IWorkService _workService;
        private readonly IImportApprovedChapters _importApprovedChapters;
        private readonly IAggregationService _aggregationService;
        private readonly ITrackedDownloadService _trackedDownloadService;
        private readonly IDownloadedChaptersImportService _downloadedChaptersImportService;
        private readonly IArchivePackExtractor _archivePackExtractor;
        private readonly IMediaFileService _mediaFileService;
        private readonly ICustomFormatCalculationService _formatCalculator;
        private readonly ILocalWorkCustomFormatCalculationService _localWorkFormatCalculator;
        private readonly IEventAggregator _eventAggregator;
        private readonly IManualImportSeriesResolver _manualImportSeriesResolver;
        private readonly IWorkFileEditionService _workFileEditionService;
        private readonly IDownloadTitleParser _downloadTitleParser;
        private readonly Logger _logger;

        public ManualImportService(IDiskProvider diskProvider,
                                   IDiskScanService diskScanService,
                                   IMakeImportDecision importDecisionMaker,
                                   ISeriesService seriesService,
                                   IWorkService workService,
                                   IAggregationService aggregationService,
                                   IImportApprovedChapters importApprovedChapters,
                                   ITrackedDownloadService trackedDownloadService,
                                   IDownloadedChaptersImportService downloadedChaptersImportService,
                                   IArchivePackExtractor archivePackExtractor,
                                   IMediaFileService mediaFileService,
                                   ILocalWorkCustomFormatCalculationService localWorkFormatCalculator,
                                   ICustomFormatCalculationService formatCalculator,
                                   IEventAggregator eventAggregator,
                                   IManualImportSeriesResolver manualImportSeriesResolver,
                                   IWorkFileEditionService workFileEditionService,
                                   IDownloadTitleParser downloadTitleParser,
                                   Logger logger)
        {
            _diskProvider = diskProvider;
            _diskScanService = diskScanService;
            _importDecisionMaker = importDecisionMaker;
            _seriesService = seriesService;
            _workService = workService;
            _aggregationService = aggregationService;
            _importApprovedChapters = importApprovedChapters;
            _trackedDownloadService = trackedDownloadService;
            _downloadedChaptersImportService = downloadedChaptersImportService;
            _archivePackExtractor = archivePackExtractor;
            _mediaFileService = mediaFileService;
            _localWorkFormatCalculator = localWorkFormatCalculator;
            _formatCalculator = formatCalculator;
            _eventAggregator = eventAggregator;
            _manualImportSeriesResolver = manualImportSeriesResolver;
            _workFileEditionService = workFileEditionService;
            _downloadTitleParser = downloadTitleParser;
            _logger = logger;
        }

        public List<ManualImportItem> GetYearMediaFiles(int seriesId, int year)
        {
            var series = _seriesService.GetSeries(seriesId);
            var directoryInfo = new DirectoryInfo(series.Path);
            var seriesFiles = _mediaFileService.GetFilesByWorks(_workService.GetYearWorks(seriesId, year).Select(w => w.Id).ToList()).Where(f => f.SeriesId == seriesId).ToList();
            var chapters = _workService.GetWorksBySeries(series.Id);

            return seriesFiles.Select(workFile => MapItem(workFile, series, directoryInfo.Name, chapters)).ToList();
        }

        public List<ManualImportItem> GetMediaFiles(int seriesId, int? volumeWorkId)
        {
            var series = _seriesService.GetSeries(seriesId);
            var directoryInfo = new DirectoryInfo(series.Path);
            var seriesFiles = volumeWorkId.HasValue ? GetVolumeFiles(seriesId, volumeWorkId.Value) : _mediaFileService.GetFilesBySeries(seriesId);
            var chapters = _workService.GetWorksBySeries(series.Id);

            var items = seriesFiles.Select(workFile => MapItem(workFile, series, directoryInfo.Name, chapters)).ToList();

            if (!volumeWorkId.HasValue && directoryInfo.Exists)
            {
                var mediaFiles = _diskScanService.FilterPaths(series.Path, _diskScanService.GetMediaFiles(series.Path)).ToList();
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
                        Works = new List<Work>(),
                        ReleaseGroup = null,
                        Quality = new QualityModel(Quality.Unknown),
                        Languages = new List<Language> { Language.Unknown },
                        Size = _diskProvider.GetMediaSize(file),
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

                if (trackedDownload?.ImportItem == null)
                {
                    return new List<ManualImportItem>();
                }

                path = trackedDownload.ImportItem.OutputPath.FullPath;
            }

            if (ReservedFolders.IsInside(path, ReservedFolders.Ignore))
            {
                return new List<ManualImportItem>();
            }

            if (!_diskProvider.FolderExists(path) || _diskProvider.IsComicFolder(path))
            {
                if (!_diskProvider.MediaExists(path))
                {
                    return new List<ManualImportItem>();
                }

                if (_archivePackExtractor.IsPack(path))
                {
                    return ProcessPack(path, downloadId, seriesId, filterExistingFiles);
                }

                var rootFolder = Path.GetDirectoryName(path);
                var series = seriesId.HasValue && _diskProvider.FolderExists(path) ? _seriesService.GetSeries(seriesId.Value) : null;

                return new List<ManualImportItem> { ProcessFile(rootFolder, rootFolder, path, downloadId, series) };
            }

            return ProcessFolder(path, path, downloadId, seriesId, filterExistingFiles);
        }

        public ManualImportItem ReprocessItem(string path, string downloadId, int seriesId, int? volumeNumber, List<int> workIds, string releaseGroup, QualityModel quality, List<Language> languages, int indexerFlags, ReleaseType releaseType)
        {
            var rootFolder = Path.GetDirectoryName(path);
            var series = _seriesService.GetSeries(seriesId);

            var languageParse = ParseLanguages(path);

            if (languageParse.Count <= 1 && languageParse.First() == Language.Unknown && series != null)
            {
                languageParse = new List<Language> { series.OriginalLanguage };
                _logger.Debug("Language couldn't be parsed from release, falling back to series original language: {0}", series.OriginalLanguage.Name);
            }

            if (workIds.Any())
            {
                var downloadClientItem = GetTrackedDownload(downloadId)?.DownloadItem;
                var chapters = _workService.GetWorks(seriesId, workIds);
                var finalReleaseGroup = releaseGroup ?? Parser.ReleaseGroupParser.ParseReleaseGroup(path);
                var finalQuality = (quality?.Quality ?? Quality.Unknown) == Quality.Unknown ? Parser.UpscaleParser.ParseFileQuality(path) : quality;
                var finalLanguages =
                    languages?.Count <= 1 && (languages?.SingleOrDefault() ?? Language.Unknown) == Language.Unknown
                        ? languageParse
                        : languages;

                var localWork = new LocalWork();
                localWork.Series = series;
                localWork.Works = chapters;
                localWork.FileChapterInfo = _diskProvider.ParsePath(path);
                localWork.DownloadClientChapterInfo = _downloadTitleParser.ParseTitle(downloadClientItem);
                localWork.DownloadItem = downloadClientItem;
                localWork.Path = path;
                localWork.SceneSource = SceneSource(series, rootFolder);
                localWork.ExistingFile = series.Path.IsParentPath(path);
                localWork.Size = _diskProvider.GetMediaSize(path);
                localWork.ReleaseGroup = finalReleaseGroup;
                localWork.Languages = finalLanguages;
                localWork.Quality = finalQuality;
                localWork.IndexerFlags = (IndexerFlags)indexerFlags;
                localWork.ReleaseType = releaseType;

                // Augment chapter file so imported files have all additional information an automatic import would
                localWork = _aggregationService.Augment(localWork, downloadClientItem);

                // Reapply the user-chosen values.
                localWork.Series = series;
                localWork.Works = chapters;
                localWork.ReleaseGroup = finalReleaseGroup ?? localWork.ReleaseGroup;
                localWork.Quality = finalQuality;
                localWork.Languages = finalLanguages;
                localWork.IndexerFlags = (IndexerFlags)indexerFlags;
                localWork.ReleaseType = releaseType;

                _localWorkFormatCalculator.UpdateChapterCustomFormats(localWork);

                var decision = _importDecisionMaker.GetDecision(localWork, downloadClientItem);

                // The user picked the chapters, so the volume no longer has to come from the file name
                var rejections = decision.Rejections.Where(r => r.Reason != ImportRejectionReason.MultiVolume).ToArray();

                return MapItem(new ImportDecision(localWork, rejections), rootFolder, downloadId, null);
            }

            // This case will happen if the user selected a volume, but didn't select the chapters in the volume then changed the language or quality.
            // Instead of overriding their volume selection let it persist and reject it with an appropriate error.

            if (volumeNumber.HasValue)
            {
                var downloadClientItem = GetTrackedDownload(downloadId)?.DownloadItem;

                var localWork = new LocalWork
                {
                    Series = series,
                    Works = new List<Work>(),
                    FileChapterInfo = _diskProvider.ParsePath(path),
                    DownloadClientChapterInfo = _downloadTitleParser.ParseTitle(downloadClientItem),
                    DownloadItem = downloadClientItem,
                    Path = path,
                    SceneSource = SceneSource(series, rootFolder),
                    ExistingFile = series.Path.IsParentPath(path),
                    Size = _diskProvider.GetMediaSize(path),
                    ReleaseGroup = releaseGroup ?? Parser.ReleaseGroupParser.ParseReleaseGroup(path),
                    Languages = languages?.Count <= 1 && (languages?.SingleOrDefault() ?? Language.Unknown) == Language.Unknown ? ParseLanguages(path) : languages,
                    Quality = (quality?.Quality ?? Quality.Unknown) == Quality.Unknown ? Parser.UpscaleParser.ParseFileQuality(path) : quality,
                    IndexerFlags = (IndexerFlags)indexerFlags,
                    ReleaseType = releaseType
                };

                return MapItem(new ImportDecision(localWork, new ImportRejection(ImportRejectionReason.NoChapters, "Chapters not selected")), rootFolder, downloadId, null);
            }

            return ProcessFile(rootFolder, rootFolder, path, downloadId, series);
        }

        private List<ManualImportItem> ProcessFolder(string rootFolder, string baseFolder, string downloadId, int? seriesId, bool filterExistingFiles)
        {
            DownloadClientItem downloadClientItem = null;
            Series series = null;
            ManualSeriesIdentification identified = default;

            var directoryInfo = new DirectoryInfo(baseFolder);

            if (seriesId.HasValue)
            {
                series = _seriesService.GetSeries(seriesId.Value);
            }
            else
            {
                var mediaFiles = _diskScanService.FilterPaths(rootFolder, _diskScanService.GetMediaFiles(baseFolder)).ToList();

                identified = _manualImportSeriesResolver.Identify(mediaFiles, directoryInfo.Name);
                series = identified.Match?.Candidate.Series ?? (mediaFiles.Count > ManualImportSeriesResolver.MaxIdentifiedFiles ? _manualImportSeriesResolver.FindSeries(directoryInfo.Name) : null);
            }

            if (downloadId.IsNotNullOrWhiteSpace())
            {
                var trackedDownload = _trackedDownloadService.Find(downloadId);
                downloadClientItem = trackedDownload.DownloadItem;

                if (series == null)
                {
                    series = trackedDownload.RemoteWork?.Series;
                }
            }

            if (series == null)
            {
                // Filter paths based on the rootFolder, so files in subfolders that should be ignored are ignored.
                // It will lead to some extra directories being checked for files, but it saves the processing of them and is cleaner than
                // teaching FilterPaths to know whether it's processing a file or a folder and changing it's filtering based on that.

                // If the series is unknown for the directory and there are more than 100 files in the folder don't process the items before returning.
                var files = _diskScanService.FilterPaths(rootFolder, _diskScanService.GetMediaFiles(baseFolder, false));

                if (files.Count > 100)
                {
                    _logger.Warn("Unable to determine series from folder name and found more than 100 files. Skipping parsing");
                    return ProcessDownloadDirectory(rootFolder, files);
                }

                var subfolders = _diskScanService.FilterPaths(rootFolder, _diskProvider.GetDirectories(baseFolder));
                var comicFolders = subfolders.Where(_diskProvider.IsComicFolder).ToList();

                var packs = files.Where(_archivePackExtractor.IsPack).ToList();
                var processedFiles = files.Except(packs).Concat(comicFolders).Select(file => ProcessFile(rootFolder, baseFolder, file, downloadId));
                var processedPacks = packs.SelectMany(pack => ProcessPack(pack, downloadId, null, filterExistingFiles));
                var processedFolders = subfolders.Except(comicFolders).SelectMany(subfolder => ProcessFolder(rootFolder, subfolder, downloadId, null, filterExistingFiles));

                return processedFiles.Concat(processedPacks).Concat(processedFolders).Where(i => i != null).ToList();
            }

            var downloadClientItemInfo = _downloadTitleParser.ParseTitle(downloadClientItem);
            var folderInfo = Parser.Parser.ParseTitle(directoryInfo.Name);
            var seriesFiles = _diskScanService.FilterPaths(rootFolder, _diskScanService.GetMediaFiles(baseFolder).ToList());
            var seriesPacks = seriesFiles.Where(_archivePackExtractor.IsPack).ToList();
            var decisions = _importDecisionMaker.GetImportDecisions(seriesFiles.Except(seriesPacks).ToList(), series, downloadClientItem, downloadClientItemInfo, folderInfo, SceneSource(series, baseFolder), filterExistingFiles, identified.Evidence);
            decisions = _manualImportSeriesResolver.ApplyMatch(decisions, identified.Match);

            return decisions.Select(decision => MapItem(decision, rootFolder, downloadId, directoryInfo.Name))
                            .Concat(seriesPacks.SelectMany(pack => ProcessPack(pack, downloadId, series.Id, filterExistingFiles)))
                            .ToList();
        }

        private List<ManualImportItem> ProcessPack(string pack, string downloadId, int? seriesId, bool filterExistingFiles)
        {
            var extraction = _archivePackExtractor.ExtractForReview(pack);

            if (!extraction.Success)
            {
                var folder = Path.GetDirectoryName(pack);

                return new List<ManualImportItem> { ProcessFile(folder, folder, pack, downloadId) };
            }

            if (!seriesId.HasValue)
            {
                seriesId = _manualImportSeriesResolver.FindSeries(Path.GetFileNameWithoutExtension(pack))?.Id;
            }

            return ProcessFolder(extraction.StagingFolder, extraction.StagingFolder, downloadId, seriesId, filterExistingFiles);
        }

        private ManualImportItem ProcessFile(string rootFolder, string baseFolder, string file, string downloadId, Series series = null)
        {
            try
            {
                var trackedDownload = GetTrackedDownload(downloadId);
                var relativeFile = baseFolder.GetRelativePath(file);
                ManualSeriesIdentification identified = default;

                var candidateMatches = new List<List<Series>>();

                if (series == null)
                {
                    identified = _manualImportSeriesResolver.Identify(new List<string> { file }, relativeFile.Split('\\', '/')[0], relativeFile);
                    series = identified.Match?.Candidate.Series;
                }

                if (trackedDownload != null && series == null)
                {
                    series = trackedDownload?.RemoteWork?.Series;
                }

                candidateMatches.Add(trackedDownload?.RemoteWork?.AmbiguousSeries);

                if (series == null)
                {
                    var localWork = new LocalWork();
                    localWork.Path = file;
                    localWork.ReleaseGroup = Parser.ReleaseGroupParser.ParseReleaseGroup(file);
                    localWork.Quality = Parser.UpscaleParser.ParseFileQuality(file);
                    localWork.Languages = ParseLanguages(file);
                    localWork.Size = _diskProvider.GetMediaSize(file);

                    var ambiguousSeries = candidateMatches.FirstOrDefault(c => c.IsAmbiguous());

                    var rejection = ambiguousSeries != null
                        ? new ImportRejection(ImportRejectionReason.MultipleSeries, ambiguousSeries.ToAmbiguousSeriesMessage())
                        : new ImportRejection(ImportRejectionReason.UnknownSeries, "Unknown Series");

                    return MapItem(new ImportDecision(localWork, rejection),
                        rootFolder,
                        downloadId,
                        null);
                }

                var downloadClientItemInfo = _downloadTitleParser.ParseTitle(trackedDownload?.DownloadItem);

                var importDecisions = _importDecisionMaker.GetImportDecisions(new List<string> { file }, series, trackedDownload?.DownloadItem, downloadClientItemInfo, null, SceneSource(series, baseFolder), true, identified.Evidence);
                importDecisions = _manualImportSeriesResolver.ApplyMatch(importDecisions, identified.Match);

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
                Size = _diskProvider.GetMediaSize(file),
                Rejections = new List<ImportRejection>()
            };
        }

        private List<ManualImportItem> ProcessDownloadDirectory(string rootFolder, List<string> mediaFiles)
        {
            var items = new List<ManualImportItem>();

            foreach (var file in mediaFiles)
            {
                var localWork = new LocalWork();
                localWork.Path = file;
                localWork.Quality = new QualityModel(Quality.Unknown);
                localWork.Languages = new List<Language> { Language.Unknown };
                localWork.Size = _diskProvider.GetMediaSize(file);

                items.Add(MapItem(new ImportDecision(localWork), rootFolder, null, null));
            }

            return items;
        }

        private bool SceneSource(Series series, string folder)
        {
            return !(series.Path.PathEquals(folder) || series.Path.IsParentPath(folder));
        }

        private List<Language> ParseLanguages(string path)
        {
            return _diskProvider.ParsePath(path)?.Languages ?? LanguageParser.ParseLanguages(path);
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

            item.Path = decision.LocalWork.Path;
            item.FolderName = folderName;
            item.RelativePath = rootFolder.GetRelativePath(decision.LocalWork.Path);
            item.Name = Path.GetFileNameWithoutExtension(decision.LocalWork.Path);
            item.DownloadId = downloadId;

            if (decision.LocalWork.Works.Any())
            {
                item.VolumeNumber = decision.LocalWork.VolumeNumber;
                item.Works = decision.LocalWork.Works;
            }

            item.ReleaseGroup = decision.LocalWork.ReleaseGroup;
            item.Quality = decision.LocalWork.Quality;
            item.Languages = decision.LocalWork.Languages;
            item.Size = _diskProvider.GetMediaSize(decision.LocalWork.Path);
            item.Rejections = decision.Rejections;
            item.SeriesMatch = decision.LocalWork.SeriesMatch;
            item.IndexerFlags = (int)decision.LocalWork.IndexerFlags;
            item.ReleaseType = decision.LocalWork.ReleaseType;

            if (decision.LocalWork.ChapterPartInfo?.IsChapterPart == true)
            {
                item.IsChapterPart = true;
                item.ChapterPart = decision.LocalWork.ChapterPartInfo.ChapterPart;
                item.ChapterPartTotal = decision.LocalWork.ChapterPartInfo.ChapterPartTotal;
            }

            if (decision.LocalWork.Series != null)
            {
                item.Series = decision.LocalWork.Series;

                if (item.VolumeNumber.HasValue)
                {
                    item.CustomFormats = _localWorkFormatCalculator.ParseChapterCustomFormats(decision.LocalWork);
                    item.CustomFormatScore = item.Series.QualityProfile?.Value.CalculateCustomFormatScore(item.CustomFormats) ?? 0;
                }
            }

            return item;
        }

        private ManualImportItem MapItem(WorkFile workFile, Series series, string folderName, List<Work> chapters)
        {
            var item = new ManualImportItem();

            item.Path = Path.Combine(series.Path, workFile.RelativePath);
            item.FolderName = folderName;
            item.RelativePath = workFile.RelativePath;
            item.Name = Path.GetFileNameWithoutExtension(workFile.Path);
            item.Series = series;
            item.VolumeNumber = workFile.VolumeNumber;
            item.Works = workFile.Works.Value;
            item.ReleaseGroup = workFile.ReleaseGroup;
            item.Quality = workFile.Quality;
            item.Languages = workFile.Languages;
            item.IndexerFlags = (int)workFile.IndexerFlags;
            item.ReleaseType = workFile.ReleaseType;
            item.Size = _diskProvider.GetMediaSize(item.Path);
            item.Rejections = Enumerable.Empty<ImportRejection>();
            item.WorkFileId = workFile.Id;
            item.IsChapterPart = workFile.IsChapterPart;
            item.ChapterPart = workFile.ChapterPart;
            item.ChapterPartTotal = workFile.ChapterPartTotal;
            item.CustomFormats = _formatCalculator.ParseCustomFormat(workFile, series);

            return item;
        }

        private List<WorkFile> GetVolumeFiles(int seriesId, int volumeWorkId)
        {
            var files = new List<WorkFile>();
            var volumeIds = new Queue<int>(new[] { volumeWorkId });
            var seen = new HashSet<int>();

            while (volumeIds.TryDequeue(out var volumeId))
            {
                if (!seen.Add(volumeId))
                {
                    continue;
                }

                var found = _mediaFileService.GetFilesByWorks(_workService.GetVolumeWorks(seriesId, volumeId).Select(w => w.Id).ToList()).Where(f => f.SeriesId == seriesId && files.All(e => e.Id != f.Id)).ToList();
                files.AddRange(found);

                foreach (var volume in found.Select(f => f.Works.Value.Where(w => w.Kind == WorkKind.Volume).ToList()).Where(v => v.Count > 1).SelectMany(v => v))
                {
                    volumeIds.Enqueue(volume.Id);
                }
            }

            return files;
        }

        public void Execute(ManualImportCommand message)
        {
            _logger.ProgressTrace("Manually importing {0} files using mode {1}", message.Files.Count, message.ImportMode);

            var refused = _workFileEditionService.Reassign(message.Files);
            var imported = new List<ImportResult>();
            var importedTrackedDownload = new List<ManuallyImportedFile>();
            var importedUntrackedDownload = new List<ImportResult>();
            var chapterParts = new List<ChapterPartImport>();

            void Import(List<ImportDecision> importDecisions, TrackedDownload trackedDownload, bool existingFile)
            {
                if (trackedDownload == null)
                {
                    var importResult = _importApprovedChapters.Import(importDecisions, !existingFile, null, message.ImportMode);

                    imported.AddRange(importResult);
                    importedUntrackedDownload.AddRange(importResult);
                }
                else
                {
                    foreach (var importResult in _importApprovedChapters.Import(importDecisions, true, trackedDownload.DownloadItem, message.ImportMode))
                    {
                        imported.Add(importResult);

                        importedTrackedDownload.Add(new ManuallyImportedFile
                        {
                            TrackedDownload = trackedDownload,
                            ImportResult = importResult
                        });
                    }
                }
            }

            for (var i = 0; i < message.Files.Count; i++)
            {
                _logger.ProgressTrace("Processing file {0} of {1}", i + 1, message.Files.Count);

                var file = message.Files[i];

                if (refused.Contains(file))
                {
                    continue;
                }

                var series = _seriesService.GetSeries(file.SeriesId);
                var chapters = _workService.GetWorks(file.SeriesId, file.WorkIds);
                var fileChapterInfo = _diskProvider.ParsePath(file.Path) ?? new ParsedWorkInfo();
                var existingFile = series.Path.IsParentPath(file.Path);

                TrackedDownload trackedDownload = null;

                var localWork = new LocalWork
                {
                    ExistingFile = existingFile,
                    Works = chapters,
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
                    localWork.DownloadClientChapterInfo = trackedDownload?.RemoteWork?.ParsedWorkInfo;
                    localWork.DownloadItem = trackedDownload?.DownloadItem;
                }

                if (file.FolderName.IsNotNullOrWhiteSpace())
                {
                    localWork.FolderChapterInfo = Parser.Parser.ParseTitle(file.FolderName);
                    localWork.SceneSource = !existingFile;
                }

                // Augment chapter file so imported files have all additional information an automatic import would
                localWork = _aggregationService.Augment(localWork, trackedDownload?.DownloadItem);

                // Apply the user-chosen values.
                localWork.Series = series;
                localWork.Works = chapters;
                localWork.ReleaseGroup = file.ReleaseGroup ?? localWork.ReleaseGroup;
                localWork.Quality = file.Quality;
                localWork.IndexerFlags = (IndexerFlags)file.IndexerFlags;
                localWork.ReleaseType = file.ReleaseType;

                if (file.Languages is { Count: > 0 } && file.Languages.All(l => l is not null && l.IsValid()))
                {
                    localWork.Languages = file.Languages;
                }

                _localWorkFormatCalculator.UpdateChapterCustomFormats(localWork);

                // TODO: Cleanup non-tracked downloads

                var importDecision = new ImportDecision(localWork);

                if (localWork.ChapterPartInfo?.IsChapterPart == true)
                {
                    chapterParts.Add(new ChapterPartImport(importDecision, trackedDownload, existingFile));
                    continue;
                }

                Import(new List<ImportDecision> { importDecision }, trackedDownload, existingFile);
            }

            foreach (var group in chapterParts.GroupBy(p => new { p.TrackedDownload, p.ExistingFile }))
            {
                Import(group.Select(p => p.Decision).ToList(), group.Key.TrackedDownload, group.Key.ExistingFile);
            }

            var importedCount = imported.Count(i => i.Result == ImportResultType.Imported);

            if (importedCount > 0)
            {
                _logger.ProgressTrace("Manually imported {0} files", importedCount);
            }

            _archivePackExtractor.CleanupReviews(message.Files.Except(refused).Select(f => f.Path));

            var untrackedImports = importedUntrackedDownload.Where(i => i.Result == ImportResultType.Imported).ToList();

            if (untrackedImports.Any())
            {
                foreach (var groupedUntrackedImport in untrackedImports.GroupBy(i => new { i.WorkFile.SeriesId, i.WorkFile.VolumeNumber }))
                {
                    var localWorks = groupedUntrackedImport.Select(u => u.ImportDecision.LocalWork).ToList();
                    var workFiles = groupedUntrackedImport.Select(u => u.WorkFile).ToList();
                    var localWork = localWorks.First();
                    var series = localWork.Series;
                    var sourcePath = localWorks.Select(l => l.Path).ToList().GetLongestCommonPath();
                    var chapters = localWorks.SelectMany(l => l.Works).ToList();
                    var parsedWorkInfo = localWork.FolderChapterInfo ?? localWork.FileChapterInfo;

                    _eventAggregator.PublishEvent(new UntrackedDownloadCompletedEvent(series, chapters, workFiles, parsedWorkInfo, sourcePath));
                }
            }

            foreach (var groupedTrackedDownload in importedTrackedDownload.GroupBy(i => i.TrackedDownload.DownloadItem.DownloadId).ToList())
            {
                var trackedDownload = groupedTrackedDownload.First().TrackedDownload;
                var importedSeries = groupedTrackedDownload.First().ImportResult.ImportDecision.LocalWork.Series;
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
                                                                .SelectMany(c => c.ImportDecision.LocalWork.Works).Select(w => w.Id).Distinct().Count() >=
                                                                    Math.Max(1, trackedDownload.RemoteWork?.Works?.Count ?? 1) &&
                                          ChapterPartValidator.FindMissingChapterPart(groupedTrackedDownload.Select(c => c.ImportResult), _mediaFileService.GetFilesByWork) == null;

                if (allChaptersImported)
                {
                    var workFiles = importedResults.Select(i => i.WorkFile).ToList();
                    var importedWorks = importedResults.SelectMany(i => i.ImportDecision.LocalWork.Works).ToList();

                    trackedDownload.State = TrackedDownloadState.Imported;
                    _eventAggregator.PublishEvent(new DownloadCompletedEvent(trackedDownload, importedSeries, importedWorks, workFiles, importedResults.First().ImportDecision.LocalWork.Release));
                }
            }

            if (refused.Any())
            {
                _logger.ProgressInfo("Skipped {0} files that don't fit their volume", refused.Count);
            }
        }

        private sealed record ChapterPartImport(ImportDecision Decision, TrackedDownload TrackedDownload, bool ExistingFile);
    }
}
