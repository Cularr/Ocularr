using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles
{
    public interface IUpgradeMediaFiles
    {
        ChapterFileMoveResult UpgradeChapterFile(ChapterFile chapterFile, LocalChapter localChapter, bool copyOnly = false);
    }

    public class UpgradeMediaFileService : IUpgradeMediaFiles
    {
        private readonly IRecycleBinProvider _recycleBinProvider;
        private readonly IMediaFileService _mediaFileService;
        private readonly IMoveChapterFiles _chapterFileMover;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public UpgradeMediaFileService(IRecycleBinProvider recycleBinProvider,
                                       IMediaFileService mediaFileService,
                                       IMoveChapterFiles chapterFileMover,
                                       IDiskProvider diskProvider,
                                       Logger logger)
        {
            _recycleBinProvider = recycleBinProvider;
            _mediaFileService = mediaFileService;
            _chapterFileMover = chapterFileMover;
            _diskProvider = diskProvider;
            _logger = logger;
        }

        public ChapterFileMoveResult UpgradeChapterFile(ChapterFile chapterFile, LocalChapter localChapter, bool copyOnly = false)
        {
            var moveFileResult = new ChapterFileMoveResult();
            var existingFiles = localChapter.Chapters
                                            .Where(e => e.ChapterFileId > 0)
                                            .Select(e => e.ChapterFile.Value)
                                            .Where(e => e != null)
                                            .GroupBy(e => e.Id)
                                            .ToList();

            var rootFolder = _diskProvider.GetParentFolder(localChapter.Series.Path);

            // If there are existing chapter files and the root folder is missing, throw, so the old file isn't left behind during the import process.
            if (existingFiles.Any() && !_diskProvider.FolderExists(rootFolder))
            {
                throw new RootFolderNotFoundException($"Root folder '{rootFolder}' was not found.");
            }

            foreach (var existingFile in existingFiles)
            {
                var file = existingFile.First();
                var chapterFilePath = Path.Combine(localChapter.Series.Path, file.RelativePath);
                var subfolder = rootFolder.GetRelativePath(_diskProvider.GetParentFolder(chapterFilePath));
                string recycleBinPath = null;

                if (_diskProvider.FileExists(chapterFilePath))
                {
                    _logger.Debug("Removing existing chapter file: {0}", file);
                    recycleBinPath = _recycleBinProvider.DeleteFile(chapterFilePath, subfolder);
                }
                else
                {
                    _logger.Warn("Existing chapter file missing from disk: {0}", chapterFilePath);
                }

                moveFileResult.OldFiles.Add(new DeletedChapterFile(file, recycleBinPath));
                _mediaFileService.Delete(file, DeleteMediaFileReason.Upgrade);
            }

            localChapter.OldFiles = moveFileResult.OldFiles;

            if (copyOnly)
            {
                moveFileResult.ChapterFile = _chapterFileMover.CopyChapterFile(chapterFile, localChapter);
            }
            else
            {
                moveFileResult.ChapterFile = _chapterFileMover.MoveChapterFile(chapterFile, localChapter);
            }

            return moveFileResult;
        }
    }
}
