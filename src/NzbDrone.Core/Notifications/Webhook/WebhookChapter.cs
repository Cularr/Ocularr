using System;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookChapter
    {
        public WebhookChapter()
        {
        }

        public WebhookChapter(Chapter chapter)
        {
            Id = chapter.Id;
            VolumeNumber = chapter.VolumeNumber;
            ChapterNumber = chapter.ChapterNumber;
            Title = chapter.Title;
            Overview = chapter.Overview;
            ReleaseDate = chapter.ReleaseDate;
            ReleaseDateUtc = chapter.ReleaseDateUtc;
            SeriesId = chapter.SeriesId;
            BakaId = chapter.BakaId;
            FinaleType = chapter.FinaleType;
        }

        public int Id { get; set; }
        public int ChapterNumber { get; set; }
        public int VolumeNumber { get; set; }
        public string Title { get; set; }
        public string Overview { get; set; }
        public string ReleaseDate { get; set; }
        public DateTime? ReleaseDateUtc { get; set; }
        public int SeriesId { get; set; }
        public int BakaId { get; set; }
        public string FinaleType { get; set; }
    }
}
