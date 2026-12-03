using System.Collections.Generic;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookWorkFileMediaInfo
    {
        public WebhookWorkFileMediaInfo()
        {
        }

        public WebhookWorkFileMediaInfo(WorkFile workFile)
        {
            ContainerFormat = workFile.MediaInfo.ContainerFormat;
            PageCount = workFile.MediaInfo.PageCount;
            ImageFormat = workFile.MediaInfo.ImageFormat;
            ImageHeight = workFile.MediaInfo.ImageHeight;
            ImageWidth = workFile.MediaInfo.ImageWidth;
            ColorProfile = ComicInfoFormatter.FormatColorProfile(workFile.MediaInfo);
            Translation = ComicInfoFormatter.FormatTranslation(workFile.MediaInfo);
            Language = workFile.MediaInfo.LanguageISO;
            Publisher = workFile.MediaInfo.Publisher;
            Writers = SplitCreators(workFile.MediaInfo.Writers);
            Colorists = SplitCreators(workFile.MediaInfo.Colorists);
            Pencillers = SplitCreators(workFile.MediaInfo.Pencillers);
            Inkers = SplitCreators(workFile.MediaInfo.Inkers);
            Letterers = SplitCreators(workFile.MediaInfo.Letterers);
            CoverArtists = SplitCreators(workFile.MediaInfo.CoverArtists);
            Translators = SplitCreators(workFile.MediaInfo.Translators);
            IsRightToLeft = workFile.MediaInfo.IsRightToLeft;
            IsUpscaled = workFile.MediaInfo.IsUpscaled;
            IsWebtoon = workFile.MediaInfo.IsWebtoon;
            IsCoverToCover = workFile.MediaInfo.IsCoverToCover;
            ContentRating = workFile.MediaInfo.ContentRating;
            StoryArc = workFile.MediaInfo.StoryArc;
            ScanInformation = workFile.MediaInfo.ScanInformation;
            QualitySource = workFile.MediaInfo.QualitySource.ToString();
        }

        public string ContainerFormat { get; set; }
        public int PageCount { get; set; }
        public string ImageFormat { get; set; }
        public int ImageHeight { get; set; }
        public int ImageWidth { get; set; }
        public string ColorProfile { get; set; }
        public string Translation { get; set; }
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
        public bool IsUpscaled { get; set; }
        public bool IsWebtoon { get; set; }
        public bool IsCoverToCover { get; set; }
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
