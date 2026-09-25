using System;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookEpisode
    {
        public WebhookEpisode()
        {
        }

        public WebhookEpisode(Episode episode)
        {
            Id = episode.Id;
            VolumeNumber = episode.VolumeNumber;
            EpisodeNumber = episode.EpisodeNumber;
            Title = episode.Title;
            Overview = episode.Overview;
            ReleaseDate = episode.ReleaseDate;
            ReleaseDateUtc = episode.ReleaseDateUtc;
            SeriesId = episode.SeriesId;
            TvdbId = episode.TvdbId;
            FinaleType = episode.FinaleType;
        }

        public int Id { get; set; }
        public int EpisodeNumber { get; set; }
        public int VolumeNumber { get; set; }
        public string Title { get; set; }
        public string Overview { get; set; }
        public string ReleaseDate { get; set; }
        public DateTime? ReleaseDateUtc { get; set; }
        public int SeriesId { get; set; }
        public int TvdbId { get; set; }
        public string FinaleType { get; set; }
    }
}
