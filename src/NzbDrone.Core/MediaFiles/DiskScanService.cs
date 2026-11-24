using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.RootFolders;

namespace NzbDrone.Core.MediaFiles
{
    public interface IDiskScanService
    {
        void Scan(Series series);
        string[] GetMediaFiles(string path, bool allDirectories = true);
        string[] GetNonMediaFiles(string path, bool allDirectories = true);
        List<string> FilterPaths(string basePath, IEnumerable<string> files, bool filterExtras = true);
    }

    public class DiskScanService :
        IDiskScanService,
        IExecute<RescanSeriesCommand>
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IMakeImportDecision _importDecisionMaker;
        private readonly IImportApprovedChapters _importApprovedChapters;
        private readonly IConfigService _configService;
        private readonly ISeriesService _seriesService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IMediaFileTableCleanupService _mediaFileTableCleanupService;
        private readonly IRootFolderService _rootFolderService;
        private readonly IUpdateComicInfo _updateComicInfoService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Lazy<IUnsortedFolderScanner> _unsortedFolderScanner;
        private readonly Logger _logger;

        public DiskScanService(IDiskProvider diskProvider,
                               IMakeImportDecision importDecisionMaker,
                               IImportApprovedChapters importApprovedChapters,
                               IConfigService configService,
                               ISeriesService seriesService,
                               IMediaFileService mediaFileService,
                               IMediaFileTableCleanupService mediaFileTableCleanupService,
                               IRootFolderService rootFolderService,
                               IUpdateComicInfo updateComicInfoService,
                               IEventAggregator eventAggregator,
                               Lazy<IUnsortedFolderScanner> unsortedFolderScanner,
                               Logger logger)
        {
            _diskProvider = diskProvider;
            _importDecisionMaker = importDecisionMaker;
            _importApprovedChapters = importApprovedChapters;
            _configService = configService;
            _seriesService = seriesService;
            _mediaFileService = mediaFileService;
            _mediaFileTableCleanupService = mediaFileTableCleanupService;
            _rootFolderService = rootFolderService;
            _updateComicInfoService = updateComicInfoService;
            _eventAggregator = eventAggregator;
            _unsortedFolderScanner = unsortedFolderScanner;
            _logger = logger;
        }

        private static readonly Regex ExcludedExtrasSubFolderRegex = new Regex(@"(?:\\|\/|^)(?:extras|extrafanart|samples|theme-music|previews?|promo(?:tional)?|teaser|trial)(?:\\|\/)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex ExcludedSubFoldersRegex = new Regex(@"(?:\\|\/|^)(?:@eadir|\.@__thumb|plex versions|\.[^\\/]+)(?:\\|\/)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex ExcludedExtraFilesRegex = new Regex(@"(-(?:other|sample|preview|promo|trial)\.[^.]+$)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex ExcludedFilesRegex = new Regex(@"^\.(_|unmanic|DS_Store$)|^Thumbs\.db$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex UpgradeBackupFolderRegex = new Regex(@"^\.ocularr-upgrade-[0-9a-f]{32}$", RegexOptions.Compiled);
        private static readonly Regex PartialFileRegex = new Regex(@"\.[0-9a-f]{32}\.partial$", RegexOptions.Compiled);

        public void Scan(Series series)
        {
            var rootFolder = _rootFolderService.GetBestRootFolderPath(series.Path);

            var seriesFolderExists = _diskProvider.FolderExists(series.Path);

            if (!seriesFolderExists)
            {
                if (!_diskProvider.FolderExists(rootFolder))
                {
                    _logger.Warn("Series' root folder ({0}) doesn't exist.", rootFolder);
                    _eventAggregator.PublishEvent(new SeriesScanSkippedEvent(series, SeriesScanSkippedReason.RootFolderDoesNotExist));
                    return;
                }

                if (_diskProvider.FolderEmpty(rootFolder))
                {
                    _logger.Warn("Series' root folder ({0}) is empty.", rootFolder);
                    _eventAggregator.PublishEvent(new SeriesScanSkippedEvent(series, SeriesScanSkippedReason.RootFolderIsEmpty));
                    return;
                }
            }

            _logger.ProgressInfo("Scanning {0}", series.Title);

            if (!seriesFolderExists)
            {
                if (_configService.CreateEmptySeriesFolders)
                {
                    if (_configService.DeleteEmptyFolders)
                    {
                        _logger.Debug("Not creating missing series folder: {0} because delete empty series folders is enabled", series.Path);
                    }
                    else
                    {
                        _logger.Debug("Creating missing series folder: {0}", series.Path);

                        _diskProvider.CreateFolder(series.Path);
                        SetPermissions(series.Path);
                    }
                }
                else
                {
                    _logger.Debug("Series folder doesn't exist: {0}", series.Path);
                }

                CleanMediaFiles(series, new List<string>());
                CompletedScanning(series, new List<string>());

                return;
            }

            try
            {
                var trackedPaths = _mediaFileService.GetFilesBySeries(series.Id).Select(f => Path.Combine(series.Path, f.RelativePath)).ToList();
                RecoverInterruptedWrites(series.Path, trackedPaths);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to recover interrupted writes in {0}, skipping scan", series.Path);
                _eventAggregator.PublishEvent(new SeriesScanSkippedEvent(series, SeriesScanSkippedReason.InterruptedWritesNotRecovered));
                return;
            }

            var mediaFilesStopwatch = Stopwatch.StartNew();
            var mediaFileList = FilterPaths(series.Path, GetMediaFiles(series.Path)).ToList();
            mediaFilesStopwatch.Stop();
            _logger.Trace("Finished getting chapter files for: {0} [{1}]", series, mediaFilesStopwatch.Elapsed);

            CleanMediaFiles(series, mediaFileList);

            var seriesFiles = _mediaFileService.GetFilesBySeries(series.Id);
            var unmappedFiles = MediaFileService.FilterExistingFiles(mediaFileList, seriesFiles, series);

            var decisionsStopwatch = Stopwatch.StartNew();
            var decisions = _importDecisionMaker.GetImportDecisions(unmappedFiles, series, false);
            decisionsStopwatch.Stop();
            _logger.Trace("Import decisions complete for: {0} [{1}]", series, decisionsStopwatch.Elapsed);
            _importApprovedChapters.Import(decisions, false);

            // Update existing files that have a different file size

            var fileInfoStopwatch = Stopwatch.StartNew();
            var filesToUpdate = new List<WorkFile>();

            foreach (var file in seriesFiles)
            {
                var path = Path.Combine(series.Path, file.RelativePath);
                var fileSize = _diskProvider.GetMediaSize(path);

                if (file.Size == fileSize)
                {
                    continue;
                }

                file.Size = fileSize;

                if (!_updateComicInfoService.Update(file, series))
                {
                    filesToUpdate.Add(file);
                }
            }

            // Update any files that had a file size change, but didn't get media info updated.
            if (filesToUpdate.Any())
            {
                _mediaFileService.Update(filesToUpdate);
            }

            fileInfoStopwatch.Stop();
            _logger.Trace("Reprocessing existing files complete for: {0} [{1}]", series, decisionsStopwatch.Elapsed);

            RemoveEmptySeriesFolder(series.Path);

            var possibleExtraFiles = new List<string>();

            if (_diskProvider.FolderExists(series.Path))
            {
                var extraFiles = GetNonMediaFiles(series.Path);
                possibleExtraFiles = FilterPaths(series.Path, extraFiles);
            }

            CompletedScanning(series, possibleExtraFiles);
        }

        private void RecoverInterruptedWrites(string folder, List<string> trackedPaths)
        {
            foreach (var partial in _diskProvider.GetFiles(folder, false).Where(f => PartialFileRegex.IsMatch(f)))
            {
                if (_diskProvider.FileGetLastWrite(partial) < DateTime.UtcNow.AddHours(-1))
                {
                    _logger.Debug("Removing leftover partial file: {0}", partial);
                    _diskProvider.DeleteFile(partial);
                }
            }

            foreach (var subfolder in _diskProvider.GetDirectories(folder))
            {
                var name = Path.GetFileName(subfolder);

                if (UpgradeBackupFolderRegex.IsMatch(name))
                {
                    RestoreUpgradeBackup(subfolder, folder, trackedPaths);
                }
                else if (!name.StartsWith('.'))
                {
                    RecoverInterruptedWrites(subfolder, trackedPaths);
                }
            }
        }

        private void RestoreUpgradeBackup(string backupFolder, string folder, List<string> trackedPaths)
        {
            foreach (var source in _diskProvider.GetFiles(backupFolder, false).Concat(_diskProvider.GetDirectories(backupFolder)).ToList())
            {
                var destination = Path.Combine(folder, Path.GetFileName(source));

                if (_diskProvider.MediaExists(destination) || !trackedPaths.Any(p => p.PathEquals(destination)))
                {
                    _logger.Warn("Keeping upgrade backup {0}, it was not restored to {1}", source, destination);
                    continue;
                }

                _logger.Info("Restoring interrupted upgrade backup to {0}", destination);

                if (_diskProvider.FolderExists(source))
                {
                    _diskProvider.MoveFolder(source, destination);
                }
                else
                {
                    _diskProvider.MoveFile(source, destination);
                }
            }

            if (_diskProvider.FolderEmpty(backupFolder))
            {
                _diskProvider.DeleteFolder(backupFolder, false);
            }
        }

        private void CleanMediaFiles(Series series, List<string> mediaFileList)
        {
            _logger.Debug("{0} Cleaning up media files in DB", series);
            _mediaFileTableCleanupService.Clean(series, mediaFileList);
        }

        private void CompletedScanning(Series series, List<string> possibleExtraFiles)
        {
            _logger.Info("Completed scanning disk for {0}", series.Title);
            _eventAggregator.PublishEvent(new SeriesScannedEvent(series, possibleExtraFiles));
        }

        public string[] GetMediaFiles(string path, bool allDirectories = true)
        {
            _logger.Debug("Scanning '{0}' for media files", path);

            var filesOnDisk = _diskProvider.GetFiles(path, allDirectories).ToList();
            var comicFolders = ComicFolder.FindComicFolders(path, filesOnDisk);

            var mediaFileList = filesOnDisk.Where(file => MediaFileExtensions.Extensions.Contains(Path.GetExtension(file)))
                                           .Where(file => !ComicFolder.IsInComicFolder(file, comicFolders))
                                           .Concat(comicFolders)
                                           .ToList();

            _logger.Trace("{0} files were found in {1}", filesOnDisk.Count, path);
            _logger.Debug("{0} media files and {1} comic folders were found in {2}", mediaFileList.Count - comicFolders.Count, comicFolders.Count, path);

            return mediaFileList.ToArray();
        }

        public string[] GetNonMediaFiles(string path, bool allDirectories = true)
        {
            _logger.Debug("Scanning '{0}' for non-media files", path);

            var filesOnDisk = _diskProvider.GetFiles(path, allDirectories).ToList();
            var comicFolders = ComicFolder.FindComicFolders(path, filesOnDisk);

            var mediaFileList = filesOnDisk.Where(file => !MediaFileExtensions.Extensions.Contains(Path.GetExtension(file)))
                                           .Where(file => !ComicFolder.IsInComicFolder(file, comicFolders))
                                           .ToList();

            _logger.Trace("{0} files were found in {1}", filesOnDisk.Count, path);
            _logger.Debug("{0} non-media files were found in {1}", mediaFileList.Count, path);

            return mediaFileList.ToArray();
        }

        public List<string> FilterPaths(string basePath, IEnumerable<string> paths, bool filterExtras = true)
        {
            var filteredPaths = paths.Where(path => !ExcludedSubFoldersRegex.IsMatch(basePath.GetRelativePath(path)))
                        .Where(path => !ExcludedFilesRegex.IsMatch(Path.GetFileName(path)))
                        .Where(path => !ReservedFolders.IsInside(path, ReservedFolders.Ignore))
                        .ToList();

            if (filterExtras)
            {
                filteredPaths = filteredPaths.Where(path => !ExcludedExtrasSubFolderRegex.IsMatch(basePath.GetRelativePath(path)))
                                             .Where(path => !ExcludedExtraFilesRegex.IsMatch(Path.GetFileName(path)))
                                             .ToList();
            }

            return filteredPaths;
        }

        public static List<string> FilteredSubFolderMatches(string subfolder)
        {
            var matches = new List<string>();

            foreach (var match in ExcludedSubFoldersRegex.Matches(subfolder))
            {
                matches.Add(match.ToString());
            }

            foreach (var match in ExcludedExtrasSubFolderRegex.Matches(subfolder))
            {
                matches.Add(match.ToString());
            }

            foreach (var match in ExcludedExtraFilesRegex.Matches(subfolder))
            {
                matches.Add(match.ToString());
            }

            return matches;
        }

        private void SetPermissions(string path)
        {
            if (!_configService.SetPermissionsLinux)
            {
                return;
            }

            try
            {
                _diskProvider.SetPermissions(path, _configService.ChmodFolder, _configService.ChownGroup);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to apply permissions to: " + path);
                _logger.Debug(ex, ex.Message);
            }
        }

        private void RemoveEmptySeriesFolder(string path)
        {
            if (_configService.DeleteEmptyFolders)
            {
                _diskProvider.RemoveEmptySubfolders(path);

                if (_diskProvider.FolderEmpty(path))
                {
                    _diskProvider.DeleteFolder(path, true);
                }
            }
        }

        public void Execute(RescanSeriesCommand message)
        {
            if (message.SeriesId.HasValue)
            {
                var series = _seriesService.GetSeries(message.SeriesId.Value);
                Scan(series);
            }
            else
            {
                var allSeries = _seriesService.GetAllSeries();

                foreach (var series in allSeries)
                {
                    Scan(series);
                }

                _unsortedFolderScanner.Value.ScanAll();
            }
        }
    }
}
