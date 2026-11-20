using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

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
        private readonly IParsingService _parsingService;
        private readonly IMakeImportDecision _importDecisionMaker;
        private readonly IImportApprovedChapters _importApprovedChapters;
        private readonly IDetectSample _detectSample;
        private readonly IArchivePackExtractor _archivePackExtractor;
        private readonly IRuntimeInfo _runtimeInfo;
        private readonly IConfigService _configService;
        private readonly IRejectedFileExtensionService _rejectedFileExtensionService;
        private readonly Logger _logger;

        public DownloadedChaptersImportService(IDiskProvider diskProvider,
                                               IDiskScanService diskScanService,
                                               ISeriesService seriesService,
                                               IParsingService parsingService,
                                               IMakeImportDecision importDecisionMaker,
                                               IImportApprovedChapters importApprovedChapters,
                                               IDetectSample detectSample,
                                               IArchivePackExtractor archivePackExtractor,
                                               IRuntimeInfo runtimeInfo,
                                               IConfigService configService,
                                               IRejectedFileExtensionService rejectedFileExtensionService,
                                               Logger logger)
        {
            _diskProvider = diskProvider;
            _diskScanService = diskScanService;
            _seriesService = seriesService;
            _parsingService = parsingService;
            _importDecisionMaker = importDecisionMaker;
            _importApprovedChapters = importApprovedChapters;
            _detectSample = detectSample;
            _archivePackExtractor = archivePackExtractor;
            _runtimeInfo = runtimeInfo;
            _configService = configService;
            _rejectedFileExtensionService = rejectedFileExtensionService;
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
            var cleanedUpName = GetCleanedUpFolderName(directoryInfo.Name);
            var series = _parsingService.GetSeries(cleanedUpName);

            if (series == null)
            {
                _logger.Debug("Unknown Series {0}", cleanedUpName);

                return new List<ImportResult>
                       {
                           UnknownSeriesResult("Unknown Series")
                       };
            }

            return ProcessFolder(directoryInfo, importMode, series, downloadClientItem);
        }

        private List<ImportResult> ProcessFolder(DirectoryInfo directoryInfo, ImportMode importMode, Series series, DownloadClientItem downloadClientItem)
        {
            if (_seriesService.SeriesPathExists(directoryInfo.FullName))
            {
                _logger.Warn("Unable to process folder that is mapped to an existing series");
                return new List<ImportResult>
                {
                    RejectionResult(ImportRejectionReason.SeriesFolder, "Import path is mapped to a series folder")
                };
            }

            var folderInfo = Parser.Parser.ParseTitle(directoryInfo.Name);
            var mediaFiles = _diskProvider.IsComicFolder(directoryInfo.FullName)
                ? new List<string> { directoryInfo.FullName }
                : _diskScanService.FilterPaths(directoryInfo.FullName, _diskScanService.GetMediaFiles(directoryInfo.FullName));
            var downloadClientItemInfo = downloadClientItem == null ? null : Parser.Parser.ParseTitle(downloadClientItem.Title);

            if (downloadClientItem == null)
            {
                foreach (var mediaFile in mediaFiles)
                {
                    if (_diskProvider.IsMediaLocked(mediaFile))
                    {
                        return new List<ImportResult>
                               {
                                   FileIsLockedResult(mediaFile)
                               };
                    }
                }
            }

            var extractions = new List<ArchivePackExtraction>();
            List<ImportResult> importResults;

            try
            {
                var unpacked = UnpackPacks(mediaFiles, extractions);
                var decisions = _importDecisionMaker.GetImportDecisions(unpacked, series, downloadClientItem, downloadClientItemInfo, folderInfo, true);
                importResults = _importApprovedChapters.Import(decisions, true, downloadClientItem, importMode);
                DeleteImportedPacks(extractions, importResults, importMode, downloadClientItem);
                importResults.AddRange(extractions.Where(e => !e.Success).Select(UnpackFailedResult));
            }
            finally
            {
                extractions.ForEach(_archivePackExtractor.Cleanup);
            }

            if (importMode == ImportMode.Auto)
            {
                importMode = (downloadClientItem == null || downloadClientItem.CanMoveFiles) ? ImportMode.Move : ImportMode.Copy;
            }

            if (importMode == ImportMode.Move &&
                importResults.Any(i => i.Result == ImportResultType.Imported) &&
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
            var series = _parsingService.GetSeries(Path.GetFileNameWithoutExtension(fileInfo.Name));

            if (series == null)
            {
                _logger.Debug("Unknown Series for file: {0}", fileInfo.Name);

                return new List<ImportResult>
                       {
                           UnknownSeriesResult(string.Format("Unknown Series for file: {0}", fileInfo.Name), fileInfo.FullName)
                       };
            }

            return ProcessFile(fileInfo, importMode, series, downloadClientItem);
        }

        private List<ImportResult> ProcessFile(FileInfo fileInfo, ImportMode importMode, Series series, DownloadClientItem downloadClientItem)
        {
            if (Path.GetFileNameWithoutExtension(fileInfo.Name).StartsWith("._"))
            {
                _logger.Debug("[{0}] starts with '._', skipping", fileInfo.FullName);

                return new List<ImportResult>
                       {
                           new ImportResult(new ImportDecision(new LocalWork { Path = fileInfo.FullName }, new ImportRejection(ImportRejectionReason.InvalidFilePath, "Invalid media file, filename starts with '._'")), "Invalid media file, filename starts with '._'")
                       };
            }

            var extension = Path.GetExtension(fileInfo.Name);

            if (FileExtensions.DangerousExtensions.Contains(extension))
            {
                return new List<ImportResult>
                {
                    new ImportResult(new ImportDecision(new LocalWork { Path = fileInfo.FullName },
                            new ImportRejection(ImportRejectionReason.DangerousFile, $"Caution: Found potentially dangerous file with extension: {extension}")),
                        $"Caution: Found potentially dangerous file with extension: {extension}")
                };
            }

            if (FileExtensions.ExecutableExtensions.Contains(extension))
            {
                return new List<ImportResult>
                {
                    new ImportResult(new ImportDecision(new LocalWork { Path = fileInfo.FullName },
                            new ImportRejection(ImportRejectionReason.ExecutableFile, $"Caution: Found executable file with extension: '{extension}'")),
                        $"Caution: Found executable file with extension: '{extension}'")
                };
            }

            if (FileExtensions.ParseUserRejectedExtensions(_configService.UserRejectedExtensions).Contains(extension))
            {
                return new List<ImportResult>
                {
                    new ImportResult(new ImportDecision(new LocalWork
                            {
                                Path = fileInfo.FullName
                            },
                            new ImportRejection(ImportRejectionReason.UserRejectedExtension, $"Caution: Found file with user defined rejected extension: '{extension}'")),
                        $"Caution: Found executable file with user defined rejected extension: '{extension}'")
                };
            }

            if (extension.IsNullOrWhiteSpace() || !MediaFileExtensions.Extensions.Contains(extension))
            {
                _logger.Debug("[{0}] has an unsupported extension: '{1}'", fileInfo.FullName, extension);

                return new List<ImportResult>
                       {
                           new ImportResult(new ImportDecision(new LocalWork { Path = fileInfo.FullName },
                               new ImportRejection(ImportRejectionReason.UnsupportedExtension, $"Invalid video file, unsupported extension: '{extension}'")),
                               $"Invalid media file, unsupported extension: '{extension}'")
                       };
            }

            if (downloadClientItem == null)
            {
                if (_diskProvider.IsFileLocked(fileInfo.FullName))
                {
                    return new List<ImportResult>
                           {
                               FileIsLockedResult(fileInfo.FullName)
                           };
                }
            }

            var downloadClientItemInfo = downloadClientItem == null ? null : Parser.Parser.ParseTitle(downloadClientItem.Title);
            var extractions = new List<ArchivePackExtraction>();

            try
            {
                var unpacked = UnpackPacks(new[] { fileInfo.FullName }, extractions);
                var decisions = _importDecisionMaker.GetImportDecisions(unpacked, series, downloadClientItem, downloadClientItemInfo, null, true);
                var importResults = _importApprovedChapters.Import(decisions, true, downloadClientItem, importMode);
                DeleteImportedPacks(extractions, importResults, importMode, downloadClientItem);
                importResults.AddRange(extractions.Where(e => !e.Success).Select(UnpackFailedResult));

                return importResults;
            }
            finally
            {
                extractions.ForEach(_archivePackExtractor.Cleanup);
            }
        }

        private List<string> UnpackPacks(IEnumerable<string> mediaFiles, List<ArchivePackExtraction> extractions)
        {
            var files = new List<string>();

            foreach (var mediaFile in mediaFiles)
            {
                if (!_archivePackExtractor.IsPack(mediaFile))
                {
                    files.Add(mediaFile);
                    continue;
                }

                _logger.Debug("Unpacking archive pack {0}", mediaFile);

                var extraction = _archivePackExtractor.Extract(mediaFile);
                extraction.Files = _diskScanService.FilterPaths(extraction.StagingFolder, extraction.Files).ToList();
                extractions.Add(extraction);
                files.AddRange(extraction.Files);
            }

            return files;
        }

        private void DeleteImportedPacks(List<ArchivePackExtraction> extractions, List<ImportResult> importResults, ImportMode importMode, DownloadClientItem downloadClientItem)
        {
            var move = importMode == ImportMode.Move || (importMode == ImportMode.Auto && (downloadClientItem == null || downloadClientItem.CanMoveFiles));

            if (!move)
            {
                return;
            }

            var imported = importResults.Where(r => r.Result == ImportResultType.Imported)
                                        .Select(r => r.ImportDecision.LocalWork.Path)
                                        .ToHashSet();

            foreach (var extraction in extractions.Where(e => e.Success && e.Files.Any() && e.Files.All(imported.Contains)))
            {
                try
                {
                    _diskProvider.DeleteFile(extraction.PackPath);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    _logger.Warn(ex, "Unable to delete imported pack {0}", extraction.PackPath);
                }
            }
        }

        private static ImportResult UnpackFailedResult(ArchivePackExtraction extraction)
        {
            return new ImportResult(new ImportDecision(new LocalWork { Path = extraction.PackPath }, new ImportRejection(ImportRejectionReason.UnpackFailed, extraction.Error)), extraction.Error);
        }

        private string GetCleanedUpFolderName(string folder)
        {
            folder = folder.Replace("_UNPACK_", "")
                           .Replace("_FAILED_", "");

            return folder;
        }

        private ImportResult FileIsLockedResult(string mediaFile)
        {
            _logger.Debug("[{0}] is currently locked by another process, skipping", mediaFile);
            return new ImportResult(new ImportDecision(new LocalWork { Path = mediaFile }, new ImportRejection(ImportRejectionReason.FileLocked, "Locked file, try again later")), "Locked file, try again later");
        }

        private ImportResult UnknownSeriesResult(string message, string mediaFile = null)
        {
            var localWork = mediaFile == null ? null : new LocalWork { Path = mediaFile };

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
