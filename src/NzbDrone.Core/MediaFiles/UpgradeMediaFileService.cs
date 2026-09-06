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
                                            .Where(f => !splitPart.HasValue || !f.IsSplitPart || f.SplitPart == splitPart || (splitPart == 1 && f.SplitPart > localWork.CompleteSplitSetTotal))
                                            .GroupBy(e => e.Id)
                                            .ToList();

            var rootFolder = _diskProvider.GetParentFolder(localWork.Series.Path);

            // If there are existing chapter files and the root folder is missing, throw, so the old file isn't left behind during the import process.
            if (existingFiles.Any() && !_diskProvider.FolderExists(rootFolder))
            {
                throw new RootFolderNotFoundException($"Root folder '{rootFolder}' was not found.");
            }

            foreach (var existingFile in existingFiles)
            {
                var file = existingFile.First();
                var workFilePath = Path.Combine(localWork.Series.Path, file.RelativePath);
                var subfolder = rootFolder.GetRelativePath(_diskProvider.GetParentFolder(workFilePath));
                string recycleBinPath = null;

                if (_diskProvider.MediaExists(workFilePath))
                {
                    _logger.Debug("Removing existing chapter file: {0}", file);
                    recycleBinPath = _recycleBinProvider.DeleteMedia(workFilePath, subfolder);
                }
                else
                {
                    _logger.Warn("Existing chapter file missing from disk: {0}", workFilePath);
                }

                moveFileResult.OldFiles.Add(new DeletedWorkFile(file, recycleBinPath));
                _mediaFileService.Delete(file, DeleteMediaFileReason.Upgrade);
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

            if (!localWork.ScriptImported)
            {
                _comicFileConverter.ConvertImported(workFile, localWork.Series);
            }

            _comicTagService.WriteTags(workFile, true);

            return moveFileResult;
        }
    }
}
