using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    public class AggregateComicInfo : IAggregateLocalWork
    {
        private static readonly Regex ChapterPartTitleRegex = new Regex(@"\(Part (?<part>\d+) of (?<total>\d+)\)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public int Order => 0;

        public LocalWork Aggregate(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            var mediaInfo = localWork.MediaInfo;

            if (mediaInfo == null && !localWork.Evidence.HasOverrides())
            {
                return localWork;
            }

            var chapterInfo = (localWork.FileChapterInfo ?? new ParsedWorkInfo()).ApplyOverrides(localWork.Evidence);
            var overrides = localWork.Evidence?.Overrides ?? EvidenceOverrides.None;

            if (mediaInfo != null)
            {
                AugmentFromMediaInfo(chapterInfo, mediaInfo, overrides);
                chapterInfo.UpdateFullVolume(localWork.Evidence);
            }

            if (localWork.FileChapterInfo == null && (chapterInfo.ChapterNumbers?.Length > 0 || chapterInfo.VolumeNumbers.Count > 0 || chapterInfo.IssueLabel.IsNotNullOrWhiteSpace()))
            {
                localWork.FileChapterInfo = chapterInfo;
            }

            if (overrides != EvidenceOverrides.None && localWork.FileChapterInfo == chapterInfo)
            {
                localWork.ReleaseType = chapterInfo.ReleaseType;
            }

            return localWork;
        }

        private void AugmentFromMediaInfo(ParsedWorkInfo chapterInfo, ComicMediaInfoModel mediaInfo, EvidenceOverrides overrides)
        {
            var parsedAsVolume = chapterInfo.VolumeNumbers.Count > 0 && (chapterInfo.ChapterNumbers == null || chapterInfo.ChapterNumbers.Length == 0);

            if (chapterInfo.SeriesTitle.IsNullOrWhiteSpace() && !mediaInfo.Series.IsNullOrWhiteSpace())
            {
                chapterInfo.SeriesTitle = mediaInfo.Series;
            }
            else if (chapterInfo.SeriesTitle.IsNullOrWhiteSpace() && !mediaInfo.Title.IsNullOrWhiteSpace())
            {
                chapterInfo.SeriesTitle = mediaInfo.Title;
            }

            if (!overrides.HasFlag(EvidenceOverrides.Volume) && chapterInfo.VolumeNumbers.FirstOrDefault() == 0 && mediaInfo.Volume.HasValue && mediaInfo.Volume.Value > 0)
            {
                chapterInfo.VolumeNumbers = [mediaInfo.Volume.Value];
            }

            if (!parsedAsVolume && !overrides.HasFlag(EvidenceOverrides.Number) &&
                (chapterInfo.ChapterNumbers == null || chapterInfo.ChapterNumbers.Length == 0) &&
                (chapterInfo.AbsoluteChapterNumbers == null || chapterInfo.AbsoluteChapterNumbers.Length == 0) &&
                Parser.Parser.TryParseTagNumber(mediaInfo.Number, out var number))
            {
                chapterInfo.ChapterNumbers = [Parser.Parser.GetWorkNumber(number, out var chapterPart)];

                if (chapterPart.HasValue)
                {
                    chapterInfo.IsChapterPart = true;
                    chapterInfo.IsDecimalChapterPart = true;
                    chapterInfo.ChapterPart = chapterPart;
                }
            }

            if (chapterInfo.IsChapterPart &&
                !chapterInfo.ChapterPartTotal.HasValue &&
                !mediaInfo.Title.IsNullOrWhiteSpace() &&
                ChapterPartTitleRegex.Match(mediaInfo.Title.Trim()) is { Success: true } match &&
                int.TryParse(match.Groups["part"].Value, out var titlePart) &&
                titlePart == chapterInfo.ChapterPart &&
                int.TryParse(match.Groups["total"].Value, out var titleTotal) &&
                titleTotal >= titlePart)
            {
                chapterInfo.ChapterPartTotal = titleTotal;
            }
        }
    }
}
