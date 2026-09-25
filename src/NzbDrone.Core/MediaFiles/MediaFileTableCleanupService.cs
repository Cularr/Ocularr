using System;
using System.Collections.Generic;
using System.IO;
using NLog;
using NzbDrone.Common;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.MediaFiles
{
    public interface IMediaFileTableCleanupService
    {
        void Clean(Series series, List<string> filesOnDisk);
    }

    public class MediaFileTableCleanupService : IMediaFileTableCleanupService
    {
        private readonly IMediaFileService _mediaFileService;
        private readonly IChapterService _chapterService;
        private readonly Logger _logger;

        public MediaFileTableCleanupService(IMediaFileService mediaFileService,
                                            IChapterService chapterService,
                                            Logger logger)
        {
            _mediaFileService = mediaFileService;
            _chapterService = chapterService;
            _logger = logger;
        }

        public void Clean(Series series, List<string> filesOnDisk)
        {
            var seriesFiles = _mediaFileService.GetFilesBySeries(series.Id);
            var chapters = _chapterService.GetChapterBySeries(series.Id);

            var filesOnDiskKeys = new HashSet<string>(filesOnDisk, PathEqualityComparer.Instance);

            foreach (var seriesFile in seriesFiles)
            {
                var chapterFile = seriesFile;
                var chapterFilePath = Path.Combine(series.Path, chapterFile.RelativePath);

                try
                {
                    if (!filesOnDiskKeys.Contains(chapterFilePath))
                    {
                        _logger.Debug("File [{0}] no longer exists on disk, removing from db", chapterFilePath);
                        _mediaFileService.Delete(seriesFile, DeleteMediaFileReason.MissingFromDisk);
                        continue;
                    }

                    if (chapters.None(e => e.ChapterFileId == chapterFile.Id))
                    {
                        _logger.Debug("File [{0}] is not assigned to any chapters, removing from db", chapterFilePath);
                        _mediaFileService.Delete(chapterFile, DeleteMediaFileReason.NoLinkedChapters);
                        continue;
                    }

// var localEpsiode = _parsingService.GetLocalChapter(chapterFile.Path, series);
//
//                    if (localEpsiode == null || chapters.Count != localEpsiode.Chapters.Count)
//                    {
//                        _logger.Debug("File [{0}] parsed chapters has changed, removing from db", chapterFile.Path);
//                        _mediaFileService.Delete(chapterFile);
//                        continue;
//                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Unable to cleanup ChapterFile in DB: {0}", chapterFile.Id);
                }
            }

            foreach (var e in chapters)
            {
                var chapter = e;

                if (chapter.ChapterFileId > 0 && seriesFiles.None(f => f.Id == chapter.ChapterFileId))
                {
                    chapter.ChapterFileId = 0;
                    _chapterService.UpdateChapter(chapter);
                }
            }
        }
    }
}
