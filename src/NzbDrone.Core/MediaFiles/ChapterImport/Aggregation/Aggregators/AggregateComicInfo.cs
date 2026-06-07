using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    public class AggregateComicInfo : IAggregateLocalWork
    {
        public int Order => 2;

        public LocalWork Aggregate(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            var mediaInfo = localWork.MediaInfo;
            if (mediaInfo == null)
            {
                return localWork;
            }

            localWork.FileChapterInfo ??= new ParsedWorkInfo();
            AugmentFromMediaInfo(localWork.FileChapterInfo, mediaInfo);
            AugmentLanguages(localWork, mediaInfo);

            return localWork;
        }

        private void AugmentFromMediaInfo(ParsedWorkInfo chapterInfo, ComicMediaInfoModel mediaInfo)
        {
            var parsedAsVolume = chapterInfo.VolumeNumbers.Length > 0 && (chapterInfo.ChapterNumbers == null || chapterInfo.ChapterNumbers.Length == 0);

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

            if (!parsedAsVolume &&
                (chapterInfo.ChapterNumbers == null || chapterInfo.ChapterNumbers.Length == 0) &&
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

        private void AugmentLanguages(LocalWork localWork, ComicMediaInfoModel mediaInfo)
        {
            if (localWork.Languages != null &&
                localWork.Languages.Count > 0 &&
                !localWork.Languages.All(l => l == Language.Unknown))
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
                localWork.Languages = [isoLanguage.Language];
            }
        }
    }
}
