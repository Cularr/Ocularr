using System.Linq;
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
            if (chapterInfo.SeriesTitle.IsNullOrWhiteSpace() && !mediaInfo.Series.IsNullOrWhiteSpace())
            {
                chapterInfo.SeriesTitle = mediaInfo.Series;
            }
            else if (chapterInfo.SeriesTitle.IsNullOrWhiteSpace() && !mediaInfo.Title.IsNullOrWhiteSpace())
            {
                chapterInfo.SeriesTitle = mediaInfo.Title;
            }

            if ((chapterInfo.VolumeNumber == null || chapterInfo.VolumeNumber == 0) && mediaInfo.Volume.HasValue && mediaInfo.Volume.Value > 0)
            {
                chapterInfo.VolumeNumber = mediaInfo.Volume.Value;
            }

            if ((chapterInfo.ChapterNumbers == null || chapterInfo.ChapterNumbers.Length == 0) &&
                !mediaInfo.Number.IsNullOrWhiteSpace())
            {
                if (decimal.TryParse(mediaInfo.Number, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var number))
                {
                    chapterInfo.ChapterNumbers = [(int)decimal.Truncate(number)];

                    if (number != decimal.Truncate(number))
                    {
                        var fractionalPart = number - decimal.Truncate(number);

                        if (fractionalPart == 0.5m || fractionalPart == 0.0m)
                        {
                            chapterInfo.Special = true;
                        }
                        else
                        {
                            chapterInfo.IsSplitChapter = true;
                            chapterInfo.SplitPart = (int)(fractionalPart * 10);
                        }
                    }
                }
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
                localChapter.Languages = [isoLanguage.Language];
            }
        }
    }
}
