using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    public class AggregateComicInfo : IAggregateLocalWork
    {
        private static readonly Regex SplitPartTitleRegex = new Regex(@"\(Part (?<part>\d+) of (?<total>\d+)\)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public int Order => 0;

        public LocalWork Aggregate(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            var mediaInfo = localWork.MediaInfo;
            if (mediaInfo == null)
            {
                return localWork;
            }

            var chapterInfo = localWork.FileChapterInfo ?? new ParsedWorkInfo();
            AugmentFromMediaInfo(chapterInfo, mediaInfo);

            if (localWork.FileChapterInfo == null && (chapterInfo.ChapterNumbers?.Length > 0 || chapterInfo.VolumeNumbers.Length > 0))
            {
                localWork.FileChapterInfo = chapterInfo;
            }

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
                if (decimal.TryParse(mediaInfo.Number, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var number) &&
                    Parser.Parser.TryGetWorkNumber(number, out var workNumber, out var splitPart))
                {
                    chapterInfo.ChapterNumbers = [workNumber];

                    if (splitPart.HasValue)
                    {
                        chapterInfo.IsSplitChapter = true;
                        chapterInfo.IsDecimalSplit = true;
                        chapterInfo.SplitPart = splitPart;
                    }
                }
            }

            if (chapterInfo.IsSplitChapter &&
                !chapterInfo.SplitTotal.HasValue &&
                !mediaInfo.Title.IsNullOrWhiteSpace() &&
                SplitPartTitleRegex.Match(mediaInfo.Title.Trim()) is { Success: true } match &&
                int.TryParse(match.Groups["part"].Value, out var titlePart) &&
                titlePart == chapterInfo.SplitPart &&
                int.TryParse(match.Groups["total"].Value, out var titleTotal) &&
                titleTotal >= titlePart)
            {
                chapterInfo.SplitTotal = titleTotal;
            }
        }
    }
}
