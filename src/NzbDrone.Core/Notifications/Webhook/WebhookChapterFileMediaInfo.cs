using System.Collections.Generic;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookChapterFileMediaInfo
    {
        public WebhookChapterFileMediaInfo()
        {
        }

        public WebhookChapterFileMediaInfo(ChapterFile chapterFile)
        {
            if (chapterFile.MediaInfo == null)
            {
                return;
            }

            ContainerFormat = chapterFile.MediaInfo.ContainerFormat;
            PageCount = chapterFile.MediaInfo.PageCount;
            ImageFormat = chapterFile.MediaInfo.ImageFormat;
            ImageHeight = chapterFile.MediaInfo.ImageHeight;
            ImageWidth = chapterFile.MediaInfo.ImageWidth;
            ColorProfile = ComicInfoFormatter.FormatColorProfile(chapterFile.MediaInfo);
            Language = chapterFile.MediaInfo.LanguageISO;
            Publisher = chapterFile.MediaInfo.Publisher;
            Writers = SplitCreators(chapterFile.MediaInfo.Writers);
            Colorists = SplitCreators(chapterFile.MediaInfo.Colorists);
            Pencillers = SplitCreators(chapterFile.MediaInfo.Pencillers);
            Inkers = SplitCreators(chapterFile.MediaInfo.Inkers);
            Letterers = SplitCreators(chapterFile.MediaInfo.Letterers);
            CoverArtists = SplitCreators(chapterFile.MediaInfo.CoverArtists);
            Translators = SplitCreators(chapterFile.MediaInfo.Translators);
            IsRightToLeft = chapterFile.MediaInfo.IsRightToLeft;
            ContentRating = chapterFile.MediaInfo.ContentRating;
            StoryArc = chapterFile.MediaInfo.StoryArc;
            ScanInformation = chapterFile.MediaInfo.ScanInformation;
            QualitySource = chapterFile.MediaInfo.QualitySource.ToString();
        }

        public string ContainerFormat { get; set; }
        public int PageCount { get; set; }
        public string ImageFormat { get; set; }
        public int ImageHeight { get; set; }
        public int ImageWidth { get; set; }
        public string ColorProfile { get; set; }
        public string Language { get; set; }
        public string Publisher { get; set; }
        public List<string> Writers { get; set; }
        public List<string> Colorists { get; set; }
        public List<string> Pencillers { get; set; }
        public List<string> Inkers { get; set; }
        public List<string> Letterers { get; set; }
        public List<string> CoverArtists { get; set; }
        public List<string> Translators { get; set; }
        public bool IsRightToLeft { get; set; }
        public string ContentRating { get; set; }
        public string StoryArc { get; set; }
        public string ScanInformation { get; set; }
        public string QualitySource { get; set; }

        private static List<string> SplitCreators(string creators)
        {
            if (creators.IsNullOrWhiteSpace())
            {
                return new List<string>();
            }

            var result = new List<string>();

            foreach (var creator in creators.Split(',', ';'))
            {
                var trimmed = creator.Trim();

                if (trimmed.IsNotNullOrWhiteSpace())
                {
                    result.Add(trimmed);
                }
            }

            return result;
        }
    }
}
