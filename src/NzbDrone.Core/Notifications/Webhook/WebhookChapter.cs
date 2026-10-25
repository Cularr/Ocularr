using System;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookChapter
    {
        public WebhookChapter()
        {
        }

        public WebhookChapter(Work chapter)
        {
            Id = chapter.Id;
            VolumeNumber = chapter.VolumeNumber;
            ChapterNumber = chapter.Number;
            NumberLabel = chapter.NumberLabel;
            Title = chapter.Title;
            Overview = chapter.Overview;
            ReleaseDate = chapter.ReleaseDate;
            ReleaseDateUtc = chapter.ReleaseDateUtc;
            SeriesId = chapter.SeriesId;
        }

        public int Id { get; set; }
        public decimal? ChapterNumber { get; set; }
        public string NumberLabel { get; set; }
        public int? VolumeNumber { get; set; }
        public string Title { get; set; }
        public string Overview { get; set; }
        public string ReleaseDate { get; set; }
        public DateTime? ReleaseDateUtc { get; set; }
        public int SeriesId { get; set; }
    }
}
