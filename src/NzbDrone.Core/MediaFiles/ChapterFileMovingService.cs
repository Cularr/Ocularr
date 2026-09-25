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

namespace NzbDrone.Core.MediaFiles
{
    public interface IMoveChapterFiles
    {
        ChapterFile MoveChapterFile(ChapterFile chapterFile, Series series);
        ChapterFile MoveChapterFile(ChapterFile chapterFile, LocalChapter localChapter);
        ChapterFile CopyChapterFile(ChapterFile chapterFile, LocalChapter localChapter);
    }

    public class ChapterFileMovingService : IMoveChapterFiles
    {
        private readonly IChapterService _chapterService;
        private readonly IUpdateChapterFileService _updateChapterFileService;
        private readonly IBuildFileNames _buildFileNames;
        private readonly IDiskTransferService _diskTransferService;
        private readonly IDiskProvider _diskProvider;
        private readonly IMediaFileAttributeService _mediaFileAttributeService;
        private readonly IImportScript _scriptImportDecider;
        private readonly IRootFolderService _rootFolderService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IConfigService _configService;
        private readonly Logger _logger;

        public ChapterFileMovingService(IChapterService chapterService,
                                IUpdateChapterFileService updateChapterFileService,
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
            _chapterService = chapterService;
            _updateChapterFileService = updateChapterFileService;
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

        public ChapterFile MoveChapterFile(ChapterFile chapterFile, Series series)
        {
            var chapters = _chapterService.GetChaptersByFileId(chapterFile.Id);
            return MoveChapterFile(chapterFile, series, chapters);
        }

        private ChapterFile MoveChapterFile(ChapterFile chapterFile, Series series, List<Chapter> chapters)
        {
            var filePath = _buildFileNames.BuildFilePath(chapters, series, chapterFile, Path.GetExtension(chapterFile.RelativePath));

            EnsureChapterFolder(chapterFile, series, chapters.Select(v => v.VolumeNumber).First(), filePath);

            _logger.Debug("Renaming chapter file: {0} to {1}", chapterFile, filePath);

            return TransferFile(chapterFile, series, chapters, filePath, TransferMode.Move);
        }

        public ChapterFile MoveChapterFile(ChapterFile chapterFile, LocalChapter localChapter)
        {
            var filePath = _buildFileNames.BuildFilePath(localChapter.Chapters, localChapter.Series, chapterFile, Path.GetExtension(localChapter.Path), null, localChapter.CustomFormats);

            EnsureChapterFolder(chapterFile, localChapter, filePath);

            _logger.Debug("Moving chapter file: {0} to {1}", chapterFile.Path, filePath);

            return TransferFile(chapterFile, localChapter.Series, localChapter.Chapters, filePath, TransferMode.Move, localChapter);
        }

        public ChapterFile CopyChapterFile(ChapterFile chapterFile, LocalChapter localChapter)
        {
            var filePath = _buildFileNames.BuildFilePath(localChapter.Chapters, localChapter.Series, chapterFile, Path.GetExtension(localChapter.Path), null, localChapter.CustomFormats);

            EnsureChapterFolder(chapterFile, localChapter, filePath);

            if (_configService.CopyUsingHardlinks)
            {
                _logger.Debug("Attempting to hardlink chapter file: {0} to {1}", chapterFile.Path, filePath);
                return TransferFile(chapterFile, localChapter.Series, localChapter.Chapters, filePath, TransferMode.HardLinkOrCopy, localChapter);
            }

            _logger.Debug("Copying chapter file: {0} to {1}", chapterFile.Path, filePath);
            return TransferFile(chapterFile, localChapter.Series, localChapter.Chapters, filePath, TransferMode.Copy, localChapter);
        }

        private ChapterFile TransferFile(ChapterFile chapterFile, Series series, List<Chapter> chapters, string destinationFilePath, TransferMode mode, LocalChapter localChapter = null)
        {
            Ensure.That(chapterFile, () => chapterFile).IsNotNull();
            Ensure.That(series, () => series).IsNotNull();
            Ensure.That(destinationFilePath, () => destinationFilePath).IsValidPath(PathValidationType.CurrentOs);

            var chapterFilePath = chapterFile.Path ?? Path.Combine(series.Path, chapterFile.RelativePath);

            if (!_diskProvider.FileExists(chapterFilePath))
            {
                throw new FileNotFoundException("Chapter file path does not exist", chapterFilePath);
            }

            if (chapterFilePath == destinationFilePath)
            {
                throw new SameFilenameException("File not moved, source and destination are the same", chapterFilePath);
            }

            chapterFile.RelativePath = series.Path.GetRelativePath(destinationFilePath);

            if (localChapter is not null)
            {
                localChapter.FileNameBeforeRename = chapterFile.RelativePath;
            }

            if (localChapter is not null && _scriptImportDecider.TryImport(chapterFilePath, destinationFilePath, localChapter, chapterFile, mode) is var scriptImportDecision && scriptImportDecision != ScriptImportDecision.DeferMove)
            {
                if (scriptImportDecision == ScriptImportDecision.RenameRequested)
                {
                    try
                    {
                        MoveChapterFile(chapterFile, series, chapterFile.Chapters);
                    }
                    catch (SameFilenameException)
                    {
                        _logger.Debug("No rename was required. File already exists at destination.");
                    }
                }
            }
            else
            {
                _diskTransferService.TransferFile(chapterFilePath, destinationFilePath, mode);
            }

            _updateChapterFileService.ChangeFileDateForFile(chapterFile, series, chapters);

            try
            {
                _mediaFileAttributeService.SetFolderLastWriteTime(series.Path, chapterFile.DateAdded);

                if (series.VolumeFolder)
                {
                    var volumeFolder = Path.GetDirectoryName(destinationFilePath);

                    _mediaFileAttributeService.SetFolderLastWriteTime(volumeFolder, chapterFile.DateAdded);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to set last write time");
            }

            _mediaFileAttributeService.SetFilePermissions(destinationFilePath);

            return chapterFile;
        }

        private void EnsureChapterFolder(ChapterFile chapterFile, LocalChapter localChapter, string filePath)
        {
            EnsureChapterFolder(chapterFile, localChapter.Series, localChapter.VolumeNumber, filePath);
        }

        private void EnsureChapterFolder(ChapterFile chapterFile, Series series, int volumeNumber, string filePath)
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
            var newEvent = new ChapterFolderCreatedEvent(series, chapterFile);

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
