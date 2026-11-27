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
        WorkFile LinkWorkFile(WorkFile workFile, Series series, List<Work> works, TransferMode mode);
    }

    public class WorkFileMovingService : IMoveWorkFiles
    {
        private readonly IWorkService _workService;
        private readonly IUpdateWorkFileService _updateWorkFileService;
        private readonly IBuildFileNames _buildFileNames;
        private readonly IDiskTransferService _diskTransferService;
        private readonly IDiskProvider _diskProvider;
        private readonly IComicContainerInspector _comicContainerInspector;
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
                                IComicContainerInspector comicContainerInspector,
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
            _comicContainerInspector = comicContainerInspector;
            _mediaFileAttributeService = mediaFileAttributeService;
            _scriptImportDecider = scriptImportDecider;
            _rootFolderService = rootFolderService;
            _eventAggregator = eventAggregator;
            _configService = configService;
            _logger = logger;
        }

        public WorkFile MoveWorkFile(WorkFile workFile, Series series)
        {
            var chapters = _workService.GetWorks(series.Id, _workService.GetWorksByFileId(workFile.Id).Select(w => w.Id));
            return MoveWorkFile(workFile, series, chapters);
        }

        private WorkFile MoveWorkFile(WorkFile workFile, Series series, List<Work> chapters)
        {
            var filePath = _buildFileNames.BuildFilePath(chapters, series, workFile, _comicContainerInspector.GetExtension(workFile.Path ?? Path.Combine(series.Path, workFile.RelativePath)));

            EnsureChapterFolder(workFile, series, chapters.Select(v => v.VolumeNumber ?? 0).First(), filePath);

            _logger.Debug("Renaming chapter file: {0} to {1}", workFile, filePath);

            return TransferFile(workFile, series, chapters, filePath, TransferMode.Move);
        }

        public WorkFile MoveWorkFile(WorkFile workFile, LocalWork localWork)
        {
            var filePath = _buildFileNames.BuildFilePath(localWork.Works, localWork.Series, workFile, _comicContainerInspector.GetExtension(localWork.Path), null, localWork.CustomFormats);

            EnsureChapterFolder(workFile, localWork, filePath);

            _logger.Debug("Moving chapter file: {0} to {1}", workFile.Path, filePath);

            return TransferFile(workFile, localWork.Series, localWork.Works, filePath, TransferMode.Move, localWork);
        }

        public WorkFile CopyWorkFile(WorkFile workFile, LocalWork localWork)
        {
            var filePath = _buildFileNames.BuildFilePath(localWork.Works, localWork.Series, workFile, _comicContainerInspector.GetExtension(localWork.Path), null, localWork.CustomFormats);

            EnsureChapterFolder(workFile, localWork, filePath);

            if (_configService.CopyUsingHardlinks)
            {
                _logger.Debug("Attempting to hardlink chapter file: {0} to {1}", workFile.Path, filePath);
                return TransferFile(workFile, localWork.Series, localWork.Works, filePath, TransferMode.HardLinkOrCopy, localWork);
            }

            _logger.Debug("Copying chapter file: {0} to {1}", workFile.Path, filePath);
            return TransferFile(workFile, localWork.Series, localWork.Works, filePath, TransferMode.Copy, localWork);
        }

        public WorkFile LinkWorkFile(WorkFile workFile, Series series, List<Work> works, TransferMode mode)
        {
            var filePath = _buildFileNames.BuildFilePath(works, series, workFile, _comicContainerInspector.GetExtension(workFile.Path));

            EnsureChapterFolder(workFile, series, works.Select(v => v.VolumeNumber ?? 0).First(), filePath);

            _logger.Debug("Linking chapter file: {0} to {1}", workFile.Path, filePath);

            return TransferFile(workFile, series, works, filePath, mode, wholeFolder: false);
        }

        private WorkFile TransferFile(WorkFile workFile, Series series, List<Work> chapters, string destinationFilePath, TransferMode mode, LocalWork localWork = null, bool? wholeFolder = null)
        {
            Ensure.That(workFile, () => workFile).IsNotNull();
            Ensure.That(series, () => series).IsNotNull();
            Ensure.That(destinationFilePath, () => destinationFilePath).IsValidPath(PathValidationType.CurrentOs);

            var workFilePath = workFile.Path ?? Path.Combine(series.Path, workFile.RelativePath);

            if (!_diskProvider.MediaExists(workFilePath))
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
            else if (_diskProvider.FolderExists(workFilePath))
            {
                TransferComicFolder(workFilePath, destinationFilePath, mode, wholeFolder ?? localWork == null);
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

            if (_diskProvider.FolderExists(destinationFilePath))
            {
                _mediaFileAttributeService.SetFolderPermissions(destinationFilePath);
                _diskProvider.GetContentFiles(destinationFilePath).ForEach(_mediaFileAttributeService.SetFilePermissions);
            }
            else
            {
                _mediaFileAttributeService.SetFilePermissions(destinationFilePath);
            }

            return workFile;
        }

        private void TransferComicFolder(string sourceFolder, string destinationFolder, TransferMode mode, bool wholeFolder)
        {
            var caseOnlyRename = wholeFolder &&
                                 sourceFolder.PathEquals(destinationFolder, StringComparison.OrdinalIgnoreCase) &&
                                 !_diskProvider.GetDirectories(Path.GetDirectoryName(destinationFolder)).Any(d => d.Equals(destinationFolder, StringComparison.Ordinal));

            if (!caseOnlyRename && (_diskProvider.FolderExists(destinationFolder) || _diskProvider.FileExists(destinationFolder)))
            {
                throw new DestinationAlreadyExistsException($"Destination already exists [{destinationFolder}]");
            }

            if (wholeFolder)
            {
                _diskTransferService.TransferFolder(sourceFolder, destinationFolder, mode);
                return;
            }

            _diskProvider.CreateFolder(destinationFolder);

            try
            {
                foreach (var file in _diskProvider.GetContentFiles(sourceFolder))
                {
                    var destination = Path.Combine(destinationFolder, sourceFolder.GetRelativePath(file));
                    var subfolder = Path.GetDirectoryName(destination);

                    if (!subfolder.PathEquals(destinationFolder))
                    {
                        _diskProvider.CreateFolder(subfolder);
                    }

                    _diskTransferService.TransferFile(file, destination, mode);
                }
            }
            catch
            {
                RollbackComicFolder(sourceFolder, destinationFolder, mode);
                throw;
            }

            if (mode == TransferMode.Move && _diskProvider.GetFiles(sourceFolder, true).Empty())
            {
                _diskProvider.DeleteFolder(sourceFolder, true);
            }
        }

        private void RollbackComicFolder(string sourceFolder, string destinationFolder, TransferMode mode)
        {
            try
            {
                string SourceOf(string file) => Path.Combine(sourceFolder, destinationFolder.GetRelativePath(file));

                if (mode == TransferMode.Move)
                {
                    foreach (var file in _diskProvider.GetFiles(destinationFolder, true).Where(f => !_diskProvider.FileExists(SourceOf(f))))
                    {
                        _diskProvider.CreateFolder(Path.GetDirectoryName(SourceOf(file)));
                        _diskTransferService.TransferFile(file, SourceOf(file), TransferMode.Move);
                    }
                }

                if (_diskProvider.GetFiles(destinationFolder, true).All(f => _diskProvider.FileExists(SourceOf(f))))
                {
                    _diskProvider.DeleteFolder(destinationFolder, true);
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Unable to roll back partial transfer to {0}", destinationFolder);
            }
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
