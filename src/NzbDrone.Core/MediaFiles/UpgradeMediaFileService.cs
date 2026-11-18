using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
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
        private readonly ISharedWorkFileTransfer _transfer;
        private readonly ILinkedWorkFileService _linkedWorkFileService;
        private readonly IUpgradableSpecification _upgradableSpecification;
        private readonly ICustomFormatCalculationService _formatService;
        private readonly IConfigService _configService;
        private readonly ISeriesService _seriesService;
        private readonly Logger _logger;

        public UpgradeMediaFileService(IRecycleBinProvider recycleBinProvider,
                                       IMediaFileService mediaFileService,
                                       IMoveWorkFiles workFileMover,
                                       IDiskProvider diskProvider,
                                       IWorkService workService,
                                       IComicTagService comicTagService,
                                       IComicFileConverter comicFileConverter,
                                       ISharedWorkFileTransfer transfer,
                                       ILinkedWorkFileService linkedWorkFileService,
                                       IUpgradableSpecification upgradableSpecification,
                                       ICustomFormatCalculationService formatService,
                                       IConfigService configService,
                                       ISeriesService seriesService,
                                       Logger logger)
        {
            _recycleBinProvider = recycleBinProvider;
            _mediaFileService = mediaFileService;
            _workFileMover = workFileMover;
            _diskProvider = diskProvider;
            _workService = workService;
            _comicTagService = comicTagService;
            _comicFileConverter = comicFileConverter;
            _transfer = transfer;
            _linkedWorkFileService = linkedWorkFileService;
            _upgradableSpecification = upgradableSpecification;
            _formatService = formatService;
            _configService = configService;
            _seriesService = seriesService;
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

            var handOver = HandOverCandidates(existingFiles.Select(g => g.First()), localWork);
            existingFiles = existingFiles.Where(g => !handOver.ContainsKey(g.Key)).ToList();

            var keepers = new Dictionary<int, List<KeptCopy>>();

            foreach (var existingFile in existingFiles)
            {
                foreach (var copy in _linkedWorkFileService.FindCopies(existingFile.First()))
                {
                    var holder = _seriesService.GetSeries(copy.SeriesId);

                    if (SameLayout(copy, workFile, localWork) && WantsUpgrade(holder, copy, workFile))
                    {
                        localWork.ReplacedCopies.Add(copy);
                        continue;
                    }

                    keepers.TryAdd(existingFile.Key, new List<KeptCopy>());
                    keepers[existingFile.Key].Add(new KeptCopy(copy, holder));
                }
            }

            var rootFolder = _diskProvider.GetParentFolder(localWork.Series.Path);

            // If there are existing chapter files and the root folder is missing, throw, so the old file isn't left behind during the import process.
            if ((existingFiles.Any() || handOver.Any()) && !_diskProvider.FolderExists(rootFolder))
            {
                throw new RootFolderNotFoundException($"Root folder '{rootFolder}' was not found.");
            }

            var backupFolderName = $".ocularr-upgrade-{Guid.NewGuid():N}";
            var oldFiles = new List<PreviousFile>();
            var handOverBackups = new Dictionary<int, FileBackup>();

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

                foreach (var candidate in handOver.Values)
                {
                    var path = Path.Combine(localWork.Series.Path, candidate.File.RelativePath);

                    if (_diskProvider.MediaExists(path))
                    {
                        var backup = Path.Combine(_diskProvider.GetParentFolder(path), backupFolderName, Path.GetFileName(path));

                        try
                        {
                            MoveMedia(path, backup);
                        }
                        catch
                        {
                            DeleteBackupFolder(backup);
                            throw;
                        }

                        handOverBackups[candidate.File.Id] = new FileBackup(path, backup);
                    }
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
                foreach (var oldFile in oldFiles.Where(f => f.Backup != null).Select(f => new FileBackup(f.Path, f.Backup)).Concat(handOverBackups.Values))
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

                        if (keepers.TryGetValue(oldFile.File.Id, out var kept) && !HoldsExtraFiles(oldFile.Backup))
                        {
                            RemoveKeptFile(oldFile.Backup, kept);
                        }
                        else
                        {
                            moveFileResult.OldFiles[i].RecycleBinPath = _recycleBinProvider.DeleteMedia(oldFile.Backup, oldFile.Subfolder);
                        }

                        DeleteBackupFolder(oldFile.Backup);
                    }
                    catch (Exception ex)
                    {
                        _logger.Warn(ex, "Unable to remove existing chapter file, it was kept at {0}", oldFile.Backup);
                    }
                }

                _mediaFileService.Delete(oldFile.File, DeleteMediaFileReason.Upgrade);
            }

            HandOver(handOver, handOverBackups, localWork, moveFileResult);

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

        private Dictionary<int, WorkFileHandOver> HandOverCandidates(IEnumerable<WorkFile> files, LocalWork localWork)
        {
            var importedIds = localWork.Works.Select(w => w.Id).ToHashSet();
            var candidates = files.Where(f => f.WorkIds().Any() && !importedIds.SetEquals(f.WorkIds())).ToList();

            var plan = _transfer.PlanHandOver(localWork.Series, candidates);

            return candidates.Where(f => plan.ContainsKey(f.Id))
                             .ToDictionary(f => f.Id, f => new WorkFileHandOver(f, plan[f.Id].WorkIds, plan[f.Id].Holder));
        }

        private void HandOver(Dictionary<int, WorkFileHandOver> candidates, Dictionary<int, FileBackup> backups, LocalWork localWork, WorkFileMoveResult moveFileResult)
        {
            var moved = new List<WorkFileTransfer>();

            foreach (var (file, workIds, holder) in candidates.Values)
            {
                if (!backups.TryGetValue(file.Id, out var staged))
                {
                    moveFileResult.OldFiles.Add(new DeletedWorkFile(file, null));
                    _mediaFileService.Delete(file, DeleteMediaFileReason.Upgrade);
                    continue;
                }

                var backup = staged.Backup;
                var renamed = _transfer.Move(localWork.Series, holder, file, workIds, new List<WorkFileWork>(), backup);

                if (renamed != null)
                {
                    moved.Add(new WorkFileTransfer(holder, renamed));

                    DeleteBackupFolder(backup);
                    continue;
                }

                var original = Path.Combine(localWork.Series.Path, file.RelativePath);
                var deleted = new DeletedWorkFile(file, null);

                try
                {
                    if (_diskProvider.MediaExists(backup))
                    {
                        var subfolder = _diskProvider.GetParentFolder(localWork.Series.Path).GetRelativePath(_diskProvider.GetParentFolder(original));
                        deleted.RecycleBinPath = _recycleBinProvider.DeleteMedia(backup, subfolder);
                    }

                    DeleteBackupFolder(backup);
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Unable to remove existing chapter file {0}", backup);
                }

                moveFileResult.OldFiles.Add(deleted);
                _mediaFileService.Delete(file, DeleteMediaFileReason.Upgrade);
            }

            _transfer.Finish(localWork.Series, moved);
        }

        private bool WantsUpgrade(Series holder, WorkFile copy, WorkFile newFile)
        {
            var profile = holder.QualityProfile.Value;
            var current = _formatService.ParseCustomFormat(copy, holder);
            var incoming = _formatService.ParseCustomFormat(newFile, holder);

            return profile.Items[profile.GetIndex(newFile.Quality.Quality).Index].Allowed &&
                   profile.CalculateCustomFormatScore(incoming) >= profile.MinFormatScore &&
                   _upgradableSpecification.CutoffNotMet(profile, copy.Quality, current, newFile.Quality) &&
                   _upgradableSpecification.IsUpgradable(profile, copy.Quality, current, newFile.Quality, incoming) == UpgradeableRejectReason.None &&
                   _upgradableSpecification.IsUpgradeAllowed(profile, copy.Quality, current, newFile.Quality, incoming) &&
                   !(_upgradableSpecification.IsRevisionUpgrade(copy.Quality, newFile.Quality) && _configService.DownloadPropersAndRepacks == ProperDownloadTypes.DoNotUpgrade);
        }

        private static bool SameLayout(WorkFile copy, WorkFile newFile, LocalWork localWork)
        {
            return copy.WorkIds().ToHashSet().SetEquals(localWork.Works.Select(w => w.Id)) &&
                   copy.IsSplitPart == newFile.IsSplitPart &&
                   copy.SplitPart == newFile.SplitPart &&
                   copy.SplitTotal == newFile.SplitTotal;
        }

        private bool HoldsExtraFiles(string path)
        {
            return _diskProvider.FolderExists(path) && _diskProvider.GetExtraFiles(path).Any();
        }

        private void RemoveKeptFile(string backup, List<KeptCopy> kept)
        {
            var missing = kept.Where(k => _diskProvider.FolderExists(_diskProvider.GetParentFolder(k.Holder.Path)))
                              .Select(k => Path.Combine(k.Holder.Path, k.Copy.RelativePath))
                              .FirstOrDefault(p => !_diskProvider.MediaExists(p));

            if (missing != null)
            {
                _logger.Debug("Moving existing chapter file to {0}, which lost its copy", missing);
                MoveMedia(backup, missing);
            }
            else if (_diskProvider.FolderExists(backup))
            {
                _diskProvider.DeleteFolder(backup, true);
            }
            else
            {
                _diskProvider.DeleteFile(backup);
            }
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

        private sealed record KeptCopy(WorkFile Copy, Series Holder);

        private sealed record PreviousFile(WorkFile File, string Path, string Backup, string Subfolder);

        private sealed record FileBackup(string Path, string Backup);
    }
}
