using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnsureThat;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles
{
    public interface IMoveWorkFiles
    {
        WorkFile MoveWorkFile(WorkFile workFile, Series series);
        WorkFile MoveWorkFile(WorkFile workFile, LocalWork localWork);
        WorkFile CopyWorkFile(WorkFile workFile, LocalWork localWork);
    }

    public class WorkFileMovingService : IMoveWorkFiles
    {
        private readonly IWorkService _workService;
        private readonly IUpdateWorkFileService _updateWorkFileService;
        private readonly IBuildFileNames _buildFileNames;
        private readonly IDiskTransferService _diskTransferService;
        private readonly IDiskProvider _diskProvider;
        private readonly IMediaFileAttributeService _mediaFileAttributeService;
        private readonly IImportScript _scriptImportDecider;
        private readonly IRootFolderService _rootFolderService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IConfigService _configService;
        private readonly Logger _logger;

        public WorkFileMovingService(IWorkService workService,
                                IUpdateWorkFileService updateWorkFileService,
                                IBuildFileNames buildFileNames,
                                IDiskTransferService diskTransferService,
                                IDiskProvider diskProvider,
                                IMediaFileAttributeService mediaFileAttributeService,
                                IImportScript scriptImportDecider,
                                IRootFolderService rootFolderService,
                                IEventAggregator eventAggregator,
                                IConfigService configService,
                                Logger logger)
        {
            _workService = workService;
            _updateWorkFileService = updateWorkFileService;
            _buildFileNames = buildFileNames;
            _diskTransferService = diskTransferService;
            _diskProvider = diskProvider;
            _mediaFileAttributeService = mediaFileAttributeService;
            _scriptImportDecider = scriptImportDecider;
            _rootFolderService = rootFolderService;
            _eventAggregator = eventAggregator;
            _configService = configService;
            _logger = logger;
        }

        public WorkFile MoveWorkFile(WorkFile workFile, Series series)
        {
            var chapters = _workService.GetWorksByFileId(workFile.Id);
            return MoveWorkFile(workFile, series, chapters);
        }

        private WorkFile MoveWorkFile(WorkFile workFile, Series series, List<Work> chapters)
        {
            var filePath = _buildFileNames.BuildFilePath(chapters, series, workFile, Path.GetExtension(workFile.RelativePath));

            EnsureChapterFolder(workFile, series, chapters.Select(v => v.VolumeNumber ?? 0).First(), filePath);

            _logger.Debug("Renaming chapter file: {0} to {1}", workFile, filePath);

            return TransferFile(workFile, series, chapters, filePath, TransferMode.Move);
        }

        public WorkFile MoveWorkFile(WorkFile workFile, LocalWork localWork)
        {
            var filePath = _buildFileNames.BuildFilePath(localWork.Works, localWork.Series, workFile, Path.GetExtension(localWork.Path), null, localWork.CustomFormats);

            EnsureChapterFolder(workFile, localWork, filePath);

            _logger.Debug("Moving chapter file: {0} to {1}", workFile.Path, filePath);

            return TransferFile(workFile, localWork.Series, localWork.Works, filePath, TransferMode.Move, localWork);
        }

        public WorkFile CopyWorkFile(WorkFile workFile, LocalWork localWork)
        {
            var filePath = _buildFileNames.BuildFilePath(localWork.Works, localWork.Series, workFile, Path.GetExtension(localWork.Path), null, localWork.CustomFormats);

            EnsureChapterFolder(workFile, localWork, filePath);

            if (_configService.CopyUsingHardlinks)
            {
                _logger.Debug("Attempting to hardlink chapter file: {0} to {1}", workFile.Path, filePath);
                return TransferFile(workFile, localWork.Series, localWork.Works, filePath, TransferMode.HardLinkOrCopy, localWork);
            }

            _logger.Debug("Copying chapter file: {0} to {1}", workFile.Path, filePath);
            return TransferFile(workFile, localWork.Series, localWork.Works, filePath, TransferMode.Copy, localWork);
        }

        private WorkFile TransferFile(WorkFile workFile, Series series, List<Work> chapters, string destinationFilePath, TransferMode mode, LocalWork localWork = null)
        {
            Ensure.That(workFile, () => workFile).IsNotNull();
            Ensure.That(series, () => series).IsNotNull();
            Ensure.That(destinationFilePath, () => destinationFilePath).IsValidPath(PathValidationType.CurrentOs);

            var workFilePath = workFile.Path ?? Path.Combine(series.Path, workFile.RelativePath);

            if (!_diskProvider.FileExists(workFilePath))
            {
                throw new FileNotFoundException("Chapter file path does not exist", workFilePath);
            }

            if (workFilePath == destinationFilePath)
            {
                throw new SameFilenameException("File not moved, source and destination are the same", workFilePath);
            }

            workFile.RelativePath = series.Path.GetRelativePath(destinationFilePath);

            if (localWork is not null)
            {
                localWork.FileNameBeforeRename = workFile.RelativePath;
            }

            if (localWork is not null && _scriptImportDecider.TryImport(workFilePath, destinationFilePath, localWork, workFile, mode) is var scriptImportDecision && scriptImportDecision != ScriptImportDecision.DeferMove)
            {
                if (scriptImportDecision == ScriptImportDecision.RenameRequested)
                {
                    try
                    {
                        MoveWorkFile(workFile, series, workFile.Works);
                    }
                    catch (SameFilenameException)
                    {
                        _logger.Debug("No rename was required. File already exists at destination.");
                    }
                }
            }
            else
            {
                _diskTransferService.TransferFile(workFilePath, destinationFilePath, mode);
            }

            _updateWorkFileService.ChangeFileDateForFile(workFile, series, chapters);

            try
            {
                _mediaFileAttributeService.SetFolderLastWriteTime(series.Path, workFile.DateAdded);

                if (series.VolumeFolder)
                {
                    var volumeFolder = Path.GetDirectoryName(destinationFilePath);

                    _mediaFileAttributeService.SetFolderLastWriteTime(volumeFolder, workFile.DateAdded);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to set last write time");
            }

            _mediaFileAttributeService.SetFilePermissions(destinationFilePath);

            return workFile;
        }

        private void EnsureChapterFolder(WorkFile workFile, LocalWork localWork, string filePath)
        {
            EnsureChapterFolder(workFile, localWork.Series, localWork.VolumeNumber, filePath);
        }

        private void EnsureChapterFolder(WorkFile workFile, Series series, int volumeNumber, string filePath)
        {
            var chapterFolder = Path.GetDirectoryName(filePath);
            var volumeFolder = _buildFileNames.BuildVolumePath(series, volumeNumber);
            var seriesFolder = series.Path;
            var rootFolder = _rootFolderService.GetBestRootFolderPath(seriesFolder);

            if (rootFolder.IsNullOrWhiteSpace())
            {
                throw new RootFolderNotFoundException($"Root folder was not found, '{seriesFolder}' is not a subdirectory of a defined root folder.");
            }

            if (!_diskProvider.FolderExists(rootFolder))
            {
                throw new RootFolderNotFoundException($"Root folder '{rootFolder}' was not found.");
            }

            var changed = false;
            var newEvent = new ChapterFolderCreatedEvent(series, workFile);

            if (!_diskProvider.FolderExists(seriesFolder))
            {
                CreateFolder(seriesFolder);
                newEvent.SeriesFolder = seriesFolder;
                changed = true;
            }

            if (seriesFolder != volumeFolder && !_diskProvider.FolderExists(volumeFolder))
            {
                CreateFolder(volumeFolder);
                newEvent.VolumeFolder = volumeFolder;
                changed = true;
            }

            if (volumeFolder != chapterFolder && !_diskProvider.FolderExists(chapterFolder))
            {
                CreateFolder(chapterFolder);
                newEvent.ChapterFolder = chapterFolder;
                changed = true;
            }

            if (changed)
            {
                _eventAggregator.PublishEvent(newEvent);
            }
        }

        private void CreateFolder(string directoryName)
        {
            Ensure.That(directoryName, () => directoryName).IsNotNullOrWhiteSpace();

            var parentFolder = new OsPath(directoryName).Directory.FullPath;
            if (!_diskProvider.FolderExists(parentFolder))
            {
                CreateFolder(parentFolder);
            }

            try
            {
                _diskProvider.CreateFolder(directoryName);
            }
            catch (IOException ex)
            {
                _logger.Error(ex, "Unable to create directory: {0}", directoryName);
            }

            _mediaFileAttributeService.SetFolderPermissions(directoryName);
        }
    }
}
