using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.RootFolders;

namespace NzbDrone.Core.MediaFiles
{
    public interface IDownloadedChaptersImportService
    {
        List<ImportResult> ProcessRootFolder(DirectoryInfo directoryInfo);
        List<ImportResult> ProcessPath(string path, ImportMode importMode = ImportMode.Auto, Series series = null, DownloadClientItem downloadClientItem = null);
        bool ShouldDeleteFolder(DirectoryInfo directoryInfo, Series series);
    }

    public class DownloadedChaptersImportService : IDownloadedChaptersImportService
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IDiskScanService _diskScanService;
        private readonly ISeriesService _seriesService;
        private readonly IDetectSample _detectSample;
        private readonly IRuntimeInfo _runtimeInfo;
        private readonly IRejectedFileExtensionService _rejectedFileExtensionService;
        private readonly IDownloadSeriesResolver _downloadSeriesResolver;
        private readonly IImportFileCheck _importFileCheck;
        private readonly IChapterBatchImporter _chapterBatchImporter;
        private readonly Logger _logger;

        public DownloadedChaptersImportService(IDiskProvider diskProvider,
                                               IDiskScanService diskScanService,
                                               ISeriesService seriesService,
                                               IDetectSample detectSample,
                                               IRuntimeInfo runtimeInfo,
                                               IRejectedFileExtensionService rejectedFileExtensionService,
                                               IDownloadSeriesResolver downloadSeriesResolver,
                                               IImportFileCheck importFileCheck,
                                               IChapterBatchImporter chapterBatchImporter,
                                               Logger logger)
        {
            _diskProvider = diskProvider;
            _diskScanService = diskScanService;
            _seriesService = seriesService;
            _detectSample = detectSample;
            _runtimeInfo = runtimeInfo;
            _rejectedFileExtensionService = rejectedFileExtensionService;
            _downloadSeriesResolver = downloadSeriesResolver;
            _importFileCheck = importFileCheck;
            _chapterBatchImporter = chapterBatchImporter;
            _logger = logger;
        }

        public List<ImportResult> ProcessRootFolder(DirectoryInfo directoryInfo)
        {
            var results = new List<ImportResult>();

            foreach (var subFolder in _diskProvider.GetDirectories(directoryInfo.FullName))
            {
                var folderResults = ProcessFolder(new DirectoryInfo(subFolder), ImportMode.Auto, null);
                results.AddRange(folderResults);
            }

            foreach (var mediaFile in _diskScanService.GetMediaFiles(directoryInfo.FullName, false))
            {
                var fileResults = ProcessFile(new FileInfo(mediaFile), ImportMode.Auto, null);
                results.AddRange(fileResults);
            }

            return results;
        }

        public List<ImportResult> ProcessPath(string path, ImportMode importMode = ImportMode.Auto, Series series = null, DownloadClientItem downloadClientItem = null)
        {
            _logger.Debug("Processing path: {0}", path);

            if (ReservedFolders.IsInside(path, ReservedFolders.Ignore))
            {
                _logger.Debug("Skipping {0}, it is inside an ignored folder", path);
                return new List<ImportResult>();
            }

            if (series != null && downloadClientItem != null && !_downloadSeriesResolver.IsGrabbed(downloadClientItem))
            {
                _logger.Debug("{0} was not grabbed, identifying its series from the files", downloadClientItem.Title);
                series = null;
            }

            if (_diskProvider.FolderExists(path))
            {
                var directoryInfo = new DirectoryInfo(path);

                if (series == null)
                {
                    return ProcessFolder(directoryInfo, importMode, downloadClientItem);
                }

                return ProcessFolder(directoryInfo, importMode, series, downloadClientItem);
            }

            if (_diskProvider.FileExists(path))
            {
                var fileInfo = new FileInfo(path);

                if (series == null)
                {
                    return ProcessFile(fileInfo, importMode, downloadClientItem);
                }

                return ProcessFile(fileInfo, importMode, series, downloadClientItem);
            }

            LogInaccessiblePathError(path);
            return new List<ImportResult>();
        }

        public bool ShouldDeleteFolder(DirectoryInfo directoryInfo, Series series)
        {
            try
            {
                var mediaFiles = _diskScanService.GetMediaFiles(directoryInfo.FullName);
                var rarFiles = _diskProvider.GetFiles(directoryInfo.FullName, true).Where(f =>
                    Path.GetExtension(f).Equals(".rar",
                        StringComparison.OrdinalIgnoreCase));

                foreach (var mediaFile in mediaFiles)
                {
                    var chapterParseResult = Parser.Parser.ParseTitle(Path.GetFileName(mediaFile));

                    if (chapterParseResult == null)
                    {
                        _logger.Warn("Unable to parse file on import: [{0}]", mediaFile);
                        return false;
                    }

                    if (chapterParseResult.IsSplitChapter)
                    {
                        _logger.Warn("Split chapter part detected: [{0}]", mediaFile);
                        return false;
                    }

                    if (_detectSample.IsSample(series, mediaFile, chapterParseResult.IsPossibleSpecialChapter || chapterParseResult.NumberedSpecial) !=
                        DetectSampleResult.Sample)
                    {
                        _logger.Warn("Non-sample file detected: [{0}]", mediaFile);
                        return false;
                    }
                }

                if (rarFiles.Any(f => _diskProvider.GetFileSize(f) > 10.Megabytes()))
                {
                    _logger.Warn("RAR file detected, will require manual cleanup");
                    return false;
                }

                return true;
            }
            catch (DirectoryNotFoundException e)
            {
                _logger.Debug(e, "Folder {0} has already been removed", directoryInfo.FullName);
                return false;
            }
            catch (Exception e)
            {
                _logger.Debug(e, "Unable to determine whether folder {0} should be removed", directoryInfo.FullName);
                return false;
            }
        }

        private List<ImportResult> ProcessFolder(DirectoryInfo directoryInfo, ImportMode importMode, DownloadClientItem downloadClientItem)
        {
            if (IsSeriesFolder(directoryInfo, out var seriesFolderResults))
            {
                return seriesFolderResults;
            }

            var cleanedUpName = GetCleanedUpFolderName(directoryInfo.Name);
            var files = _diskProvider.IsComicFolder(directoryInfo.FullName)
                ? new List<string> { directoryInfo.FullName }
                : _diskScanService.FilterPaths(directoryInfo.FullName, _diskScanService.GetMediaFiles(directoryInfo.FullName)).ToList();
            var (series, match, ambiguousSeries, evidence) = _downloadSeriesResolver.Resolve(files, cleanedUpName, downloadClientItem?.Title);

            if (series == null)
            {
                _logger.Debug("Unknown Series {0}", cleanedUpName);

                return new List<ImportResult>
                       {
                           UnknownSeriesResult("Unknown Series", ambiguousSeries)
                       };
            }

            return ProcessFolder(directoryInfo, importMode, series, downloadClientItem, match, evidence);
        }

        private List<ImportResult> ProcessFolder(DirectoryInfo directoryInfo, ImportMode importMode, Series series, DownloadClientItem downloadClientItem, LocalSeriesGroup match = null, IReadOnlyDictionary<string, LocalWorkEvidence> evidence = null)
        {
            if (IsSeriesFolder(directoryInfo, out var seriesFolderResults))
            {
                return seriesFolderResults;
            }

            var folderInfo = Parser.Parser.ParseTitle(directoryInfo.Name);
            var mediaFiles = _diskProvider.IsComicFolder(directoryInfo.FullName)
                ? new List<string> { directoryInfo.FullName }
                : _diskScanService.FilterPaths(directoryInfo.FullName, _diskScanService.GetMediaFiles(directoryInfo.FullName));

            if (downloadClientItem == null)
            {
                foreach (var mediaFile in mediaFiles)
                {
                    if (_diskProvider.IsMediaLocked(mediaFile))
                    {
                        return new List<ImportResult>
                               {
                                   _importFileCheck.LockedResult(mediaFile)
                               };
                    }
                }
            }

            var importResults = _chapterBatchImporter.Import(new[] { new ChapterImportBatch(folderInfo, mediaFiles) }, importMode, series, downloadClientItem, match, evidence);

            if (importMode == ImportMode.Auto)
            {
                importMode = (downloadClientItem == null || downloadClientItem.CanMoveFiles) ? ImportMode.Move : ImportMode.Copy;
            }

            if (importMode == ImportMode.Move &&
                importResults.Any(i => i.Result == ImportResultType.Imported) &&
                !ReservedFolders.IsInside(directoryInfo.FullName, ReservedFolders.Unsorted) &&
                ShouldDeleteFolder(directoryInfo, series))
            {
                _logger.Debug("Deleting folder after importing valid files");

                try
                {
                    _diskProvider.DeleteFolder(directoryInfo.FullName, true);
                }
                catch (IOException e)
                {
                    _logger.Debug(e, "Unable to delete folder after importing: {0}", e.Message);
                }
            }
            else if (importResults.Empty())
            {
                importResults.AddIfNotNull(CheckEmptyResultForIssue(directoryInfo.FullName));
            }

            return importResults;
        }

        private List<ImportResult> ProcessFile(FileInfo fileInfo, ImportMode importMode, DownloadClientItem downloadClientItem)
        {
            var (series, match, ambiguousSeries, evidence) = _downloadSeriesResolver.Resolve(new List<string> { fileInfo.FullName }, Path.GetFileNameWithoutExtension(fileInfo.Name), downloadClientItem?.Title);

            if (series == null)
            {
                _logger.Debug("Unknown Series for file: {0}", fileInfo.Name);

                return new List<ImportResult>
                       {
                           UnknownSeriesResult(string.Format("Unknown Series for file: {0}", fileInfo.Name), ambiguousSeries, fileInfo.FullName)
                       };
            }

            return ProcessFile(fileInfo, importMode, series, downloadClientItem, match, evidence);
        }

        private List<ImportResult> ProcessFile(FileInfo fileInfo, ImportMode importMode, Series series, DownloadClientItem downloadClientItem, LocalSeriesGroup match = null, IReadOnlyDictionary<string, LocalWorkEvidence> evidence = null)
        {
            var rejection = _importFileCheck.Check(fileInfo, downloadClientItem);

            if (rejection != null)
            {
                return new List<ImportResult> { rejection };
            }

            return _chapterBatchImporter.Import(new[] { new ChapterImportBatch(null, new List<string> { fileInfo.FullName }) }, importMode, series, downloadClientItem, match, evidence);
        }

        private bool IsSeriesFolder(DirectoryInfo directoryInfo, out List<ImportResult> results)
        {
            results = null;

            if (!_seriesService.SeriesPathExists(directoryInfo.FullName))
            {
                return false;
            }

            _logger.Warn("Unable to process folder that is mapped to an existing series");
            results = new List<ImportResult>
            {
                RejectionResult(ImportRejectionReason.SeriesFolder, "Import path is mapped to a series folder")
            };

            return true;
        }

        private string GetCleanedUpFolderName(string folder)
        {
            folder = folder.Replace("_UNPACK_", "")
                           .Replace("_FAILED_", "");

            return folder;
        }

        private ImportResult UnknownSeriesResult(string message, List<Series> ambiguousSeries, string mediaFile = null)
        {
            var localWork = mediaFile == null ? null : new LocalWork { Path = mediaFile };

            if (ambiguousSeries.IsAmbiguous())
            {
                var multipleSeriesMessage = ambiguousSeries.ToAmbiguousSeriesMessage();
                var errorMessage = mediaFile == null ? multipleSeriesMessage : $"{multipleSeriesMessage} (file: {Path.GetFileName(mediaFile)})";

                return new ImportResult(new ImportDecision(localWork, new ImportRejection(ImportRejectionReason.MultipleSeries, multipleSeriesMessage)), errorMessage);
            }

            return new ImportResult(new ImportDecision(localWork, new ImportRejection(ImportRejectionReason.UnknownSeries, "Unknown Series")), message);
        }

        private ImportResult RejectionResult(ImportRejectionReason reason, string message)
        {
            return new ImportResult(new ImportDecision(null, new ImportRejection(reason, message)), message);
        }

        private ImportResult CheckEmptyResultForIssue(string folder)
        {
            var files = _diskProvider.GetFiles(folder, true);
            var rejection = _rejectedFileExtensionService.GetRejection(files);

            if (rejection != null)
            {
                return RejectionResult(rejection.Reason, rejection.Message);
            }

            return null;
        }

        private void LogInaccessiblePathError(string path)
        {
            if (_runtimeInfo.IsWindowsService)
            {
                var mounts = _diskProvider.GetMounts();
                var mount = mounts.FirstOrDefault(m => m.RootDirectory == Path.GetPathRoot(path));

                if (mount == null)
                {
                    _logger.Error("Import failed, path does not exist or is not accessible by Ocularr: {0}. Unable to find a volume mounted for the path. If you're using a mapped network drive see the FAQ for more info", path);
                    return;
                }

                if (mount.DriveType == DriveType.Network)
                {
                    _logger.Error("Import failed, path does not exist or is not accessible by Ocularr: {0}. It's recommended to avoid mapped network drives when running as a Windows service. See the FAQ for more info", path);
                    return;
                }
            }

            if (OsInfo.IsWindows)
            {
                if (path.StartsWith(@"\\"))
                {
                    _logger.Error("Import failed, path does not exist or is not accessible by Ocularr: {0}. Ensure the user running Ocularr has access to the network share", path);
                    return;
                }
            }

            _logger.Error("Import failed, path does not exist or is not accessible by Ocularr: {0}. Ensure the path exists and the user running Ocularr has the correct permissions to access this file/folder", path);
        }
    }
}
