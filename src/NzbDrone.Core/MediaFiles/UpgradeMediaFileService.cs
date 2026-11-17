using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles
{
    public interface IUpgradeMediaFiles
    {
        WorkFileMoveResult UpgradeWorkFile(WorkFile workFile, LocalWork localWork, bool copyOnly = false);
    }

    public class UpgradeMediaFileService : IUpgradeMediaFiles
    {
        private readonly IRecycleBinProvider _recycleBinProvider;
        private readonly IMediaFileService _mediaFileService;
        private readonly IMoveWorkFiles _workFileMover;
        private readonly IDiskProvider _diskProvider;
        private readonly IWorkService _workService;
        private readonly IComicTagService _comicTagService;
        private readonly IComicFileConverter _comicFileConverter;
        private readonly Logger _logger;

        public UpgradeMediaFileService(IRecycleBinProvider recycleBinProvider,
                                       IMediaFileService mediaFileService,
                                       IMoveWorkFiles workFileMover,
                                       IDiskProvider diskProvider,
                                       IWorkService workService,
                                       IComicTagService comicTagService,
                                       IComicFileConverter comicFileConverter,
                                       Logger logger)
        {
            _recycleBinProvider = recycleBinProvider;
            _mediaFileService = mediaFileService;
            _workFileMover = workFileMover;
            _diskProvider = diskProvider;
            _workService = workService;
            _comicTagService = comicTagService;
            _comicFileConverter = comicFileConverter;
            _logger = logger;
        }

        public WorkFileMoveResult UpgradeWorkFile(WorkFile workFile, LocalWork localWork, bool copyOnly = false)
        {
            var moveFileResult = new WorkFileMoveResult();
            var splitPart = localWork.SplitChapterInfo?.SplitPartNumber;
            var coveredFiles = _workService.GetCoverage(localWork.Works).Files;

            if (!localWork.Series.QualityProfile.Value.PartialUpgradeAllowed)
            {
                coveredFiles = coveredFiles.Concat(localWork.Works.Where(e => e.FileState is WorkFileState.Direct or WorkFileState.Partial).SelectMany(e => e.WorkFiles.Value)).ToList();
            }

            var existingFiles = coveredFiles
                                            .Where(f => f.SeriesId == localWork.Series.Id)
                                            .Where(f => !splitPart.HasValue || !f.IsSplitPart || f.SplitPart == splitPart || (splitPart == 1 && f.SplitPart > localWork.CompleteSplitSetTotal))
                                            .GroupBy(e => e.Id)
                                            .ToList();

            var rootFolder = _diskProvider.GetParentFolder(localWork.Series.Path);

            // If there are existing chapter files and the root folder is missing, throw, so the old file isn't left behind during the import process.
            if (existingFiles.Any() && !_diskProvider.FolderExists(rootFolder))
            {
                throw new RootFolderNotFoundException($"Root folder '{rootFolder}' was not found.");
            }

            var backupFolderName = $".ocularr-upgrade-{Guid.NewGuid():N}";
            var oldFiles = new List<PreviousFile>();

            try
            {
                foreach (var existingFile in existingFiles)
                {
                    var file = existingFile.First();
                    var workFilePath = Path.Combine(localWork.Series.Path, file.RelativePath);
                    var subfolder = rootFolder.GetRelativePath(_diskProvider.GetParentFolder(workFilePath));
                    string backupPath = null;

                    if (_diskProvider.MediaExists(workFilePath))
                    {
                        _logger.Debug("Moving existing chapter file aside: {0}", file);
                        var backup = Path.Combine(_diskProvider.GetParentFolder(workFilePath), backupFolderName, Path.GetFileName(workFilePath));

                        try
                        {
                            MoveMedia(workFilePath, backup);
                        }
                        catch
                        {
                            DeleteBackupFolder(backup);
                            throw;
                        }

                        backupPath = backup;
                    }
                    else
                    {
                        _logger.Warn("Existing chapter file missing from disk: {0}", workFilePath);
                    }

                    oldFiles.Add(new PreviousFile(file, workFilePath, backupPath, subfolder));
                    moveFileResult.OldFiles.Add(new DeletedWorkFile(file, null));
                }

                localWork.OldFiles = moveFileResult.OldFiles;

                if (copyOnly)
                {
                    moveFileResult.WorkFile = _workFileMover.CopyWorkFile(workFile, localWork);
                }
                else
                {
                    moveFileResult.WorkFile = _workFileMover.MoveWorkFile(workFile, localWork);
                }
            }
            catch
            {
                foreach (var oldFile in oldFiles.Where(f => f.Backup != null))
                {
                    try
                    {
                        _logger.Debug("Restoring existing chapter file: {0}", oldFile.Path);
                        MoveMedia(oldFile.Backup, oldFile.Path);
                        DeleteBackupFolder(oldFile.Backup);
                    }
                    catch (Exception ex)
                    {
                        _logger.Error(ex, "Unable to restore existing chapter file from {0} to {1}", oldFile.Backup, oldFile.Path);
                    }
                }

                throw;
            }

            for (var i = 0; i < oldFiles.Count; i++)
            {
                var oldFile = oldFiles[i];

                if (oldFile.Backup != null)
                {
                    try
                    {
                        _logger.Debug("Removing existing chapter file: {0}", oldFile.File);
                        moveFileResult.OldFiles[i].RecycleBinPath = _recycleBinProvider.DeleteMedia(oldFile.Backup, oldFile.Subfolder);
                        DeleteBackupFolder(oldFile.Backup);
                    }
                    catch (Exception ex)
                    {
                        _logger.Warn(ex, "Unable to remove existing chapter file, it was kept at {0}", oldFile.Backup);
                    }
                }

                _mediaFileService.Delete(oldFile.File, DeleteMediaFileReason.Upgrade);
            }

            if (!localWork.ScriptImported)
            {
                _comicFileConverter.ConvertImported(workFile, localWork.Series);
            }

            try
            {
                _comicTagService.WriteTags(workFile, true);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to write tags for {0}", workFile.Path);
            }

            return moveFileResult;
        }

        private void MoveMedia(string source, string destination)
        {
            _diskProvider.CreateFolder(_diskProvider.GetParentFolder(destination));

            if (_diskProvider.FolderExists(source))
            {
                _diskProvider.MoveFolder(source, destination);
            }
            else
            {
                _diskProvider.MoveFile(source, destination);
            }
        }

        private void DeleteBackupFolder(string backupPath)
        {
            var folder = _diskProvider.GetParentFolder(backupPath);

            try
            {
                if (_diskProvider.FolderExists(folder) && _diskProvider.FolderEmpty(folder))
                {
                    _diskProvider.DeleteFolder(folder, false);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to remove upgrade backup folder: {0}", folder);
            }
        }

        private sealed record PreviousFile(WorkFile File, string Path, string Backup, string Subfolder);
    }
}
