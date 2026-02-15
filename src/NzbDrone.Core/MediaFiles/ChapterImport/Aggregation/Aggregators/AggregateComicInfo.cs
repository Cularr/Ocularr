using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    public class AggregateComicInfo : IAggregateLocalChapter
    {
        public int Order => 2;

        private readonly Logger _logger;

        public AggregateComicInfo(Logger logger)
        {
            _logger = logger;
        }

        public LocalChapter Aggregate(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            var mediaInfo = localChapter.MediaInfo;
            if (mediaInfo == null)
            {
                return localChapter;
            }

            localChapter.FileChapterInfo ??= new ParsedChapterInfo();
            AugmentFromMediaInfo(localChapter.FileChapterInfo, mediaInfo);
            AugmentLanguages(localChapter, mediaInfo);

            return localChapter;
        }

        private void AugmentFromMediaInfo(ParsedChapterInfo chapterInfo, ComicMediaInfoModel mediaInfo)
        {
            if (chapterInfo.SeriesTitle.IsNullOrWhiteSpace() && !mediaInfo.Title.IsNullOrWhiteSpace())
            {
                chapterInfo.SeriesTitle = mediaInfo.Title;
            }
        }

        private void AugmentLanguages(LocalChapter localChapter, ComicMediaInfoModel mediaInfo)
        {
            if (localChapter.Languages != null &&
                localChapter.Languages.Count > 0 &&
                !localChapter.Languages.All(l => l == Language.Unknown))
            {
                return;
            }

            if (mediaInfo.LanguageISO.IsNullOrWhiteSpace())
            {
                return;
            }

            var isoLanguage = IsoLanguages.Find(mediaInfo.LanguageISO);
            if (isoLanguage != null)
            {
                localChapter.Languages = new List<Language> { isoLanguage.Language };
            }
        }
    }
}
