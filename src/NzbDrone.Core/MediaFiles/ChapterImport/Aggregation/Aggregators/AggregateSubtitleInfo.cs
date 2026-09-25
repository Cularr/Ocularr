using System;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Extras.Subtitles;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    public class AggregateSubtitleInfo : IAggregateLocalChapter
    {
        public int Order => 2;

        private readonly Logger _logger;

        public AggregateSubtitleInfo(Logger logger)
        {
            _logger = logger;
        }

        public LocalChapter Aggregate(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            var path = localChapter.Path;
            var isSubtitleFile = SubtitleFileExtensions.Extensions.Contains(Path.GetExtension(path));

            if (!isSubtitleFile)
            {
                return localChapter;
            }

            if (localChapter.Chapters.Empty())
            {
                return localChapter;
            }

            var firstChapter = localChapter.Chapters.First();
            var chapterFile = firstChapter.ChapterFile.Value;
            localChapter.SubtitleInfo = CleanSubtitleTitleInfo(chapterFile, path, localChapter.FileNameBeforeRename);

            return localChapter;
        }

        public SubtitleTitleInfo CleanSubtitleTitleInfo(ChapterFile chapterFile, string path, string fileNameBeforeRename)
        {
            var subtitleTitleInfo = LanguageParser.ParseSubtitleLanguageInformation(path);

            var chapterFileTitle = Path.GetFileNameWithoutExtension(fileNameBeforeRename ?? chapterFile.RelativePath);
            var originalChapterFileTitle = Path.GetFileNameWithoutExtension(chapterFile.OriginalFilePath) ?? string.Empty;

            if (subtitleTitleInfo.TitleFirst && (chapterFileTitle.Contains(subtitleTitleInfo.RawTitle, StringComparison.OrdinalIgnoreCase) || originalChapterFileTitle.Contains(subtitleTitleInfo.RawTitle, StringComparison.OrdinalIgnoreCase)))
            {
                _logger.Debug("Subtitle title '{0}' is in chapter file title '{1}'. Removing from subtitle title.", subtitleTitleInfo.RawTitle, chapterFileTitle);

                subtitleTitleInfo = LanguageParser.ParseBasicSubtitle(path);
            }

            var cleanedTags = subtitleTitleInfo.LanguageTags.Where(t => !chapterFileTitle.Contains(t, StringComparison.OrdinalIgnoreCase)).ToList();

            if (cleanedTags.Count != subtitleTitleInfo.LanguageTags.Count)
            {
                _logger.Debug("Removed language tags '{0}' from subtitle title '{1}'.", string.Join(", ", subtitleTitleInfo.LanguageTags.Except(cleanedTags)), subtitleTitleInfo.RawTitle);
                subtitleTitleInfo.LanguageTags = cleanedTags;
            }

            return subtitleTitleInfo;
        }
    }
}
