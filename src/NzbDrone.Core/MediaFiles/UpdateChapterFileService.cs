using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IUpdateChapterFileService
    {
        void ChangeFileDateForFile(ChapterFile chapterFile, Series series, List<Chapter> chapters);
    }

    public class UpdateChapterFileService : IUpdateChapterFileService,
                                            IHandle<SeriesScannedEvent>
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IConfigService _configService;
        private readonly IChapterService _chapterService;
        private readonly Logger _logger;

        public UpdateChapterFileService(IDiskProvider diskProvider,
                                        IConfigService configService,
                                        IChapterService chapterService,
                                        Logger logger)
        {
            _diskProvider = diskProvider;
            _configService = configService;
            _chapterService = chapterService;
            _logger = logger;
        }

        public void ChangeFileDateForFile(ChapterFile chapterFile, Series series, List<Chapter> chapters)
        {
            ChangeFileDate(chapterFile, series, chapters);
        }

        private bool ChangeFileDate(ChapterFile chapterFile, Series series, List<Chapter> chapters)
        {
            var chapterFilePath = Path.Combine(series.Path, chapterFile.RelativePath);
            var releaseDateUtc = chapters.First().ReleaseDateUtc;

            if (!releaseDateUtc.HasValue)
            {
                return false;
            }

            return _configService.FileDate switch
            {
                FileDateType.LocalReleaseDate =>
                    ChangeFileDateToLocalDate(chapterFilePath, releaseDateUtc.Value.ToLocalTime()),

                // Intentionally pass UTC as local per user preference
                FileDateType.UtcReleaseDate =>
                    ChangeFileDateToLocalDate(
                        chapterFilePath,
                        DateTime.SpecifyKind(releaseDateUtc.Value, DateTimeKind.Local)),

                _ => false,
            };
        }

        private bool ChangeFileDateToLocalDate(string filePath, DateTime localDate)
        {
            // FileGetLastWrite returns UTC; convert to local to compare
            var oldLastWrite = _diskProvider.FileGetLastWrite(filePath).ToLocalTime();

            if (OsInfo.IsNotWindows && localDate.ToUniversalTime() < DateTimeExtensions.EpochTime)
            {
                _logger.Debug("Setting date of file to 1970-01-01 as actual releasedate is before that time and will not be set properly");
                localDate = DateTimeExtensions.EpochTime.ToLocalTime();
            }

            if (!DateTime.Equals(localDate.WithoutTicks(), oldLastWrite.WithoutTicks()))
            {
                try
                {
                    // Preserve prior mtime subseconds per https://github.com/Sonarr/Sonarr/issues/7228
                    var mtime = localDate.WithTicksFrom(oldLastWrite);

                    _diskProvider.FileSetLastWriteTime(filePath, mtime);
                    _logger.Debug("Date of file [{0}] changed from '{1}' to '{2}'", filePath, oldLastWrite, mtime);

                    return true;
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Unable to set date of file [" + filePath + "]");
                }
            }

            return false;
        }

        public void Handle(SeriesScannedEvent message)
        {
            if (_configService.FileDate == FileDateType.None)
            {
                return;
            }

            var chapters = _chapterService.ChaptersWithFiles(message.Series.Id);

            var chapterFiles = new List<ChapterFile>();
            var updated = new List<ChapterFile>();

            foreach (var group in chapters.GroupBy(e => e.ChapterFileId))
            {
                var chaptersInFile = group.Select(e => e).ToList();
                var chapterFile = chaptersInFile.First().ChapterFile;

                chapterFiles.Add(chapterFile);

                if (ChangeFileDate(chapterFile, message.Series, chaptersInFile))
                {
                    updated.Add(chapterFile);
                }
            }

            if (updated.Any())
            {
                _logger.ProgressDebug("Changed file date for {0} files of {1} in {2}", updated.Count, chapterFiles.Count, message.Series.Title);
            }
            else
            {
                _logger.ProgressDebug("No file dates changed for {0}", message.Series.Title);
            }
        }
    }
}
