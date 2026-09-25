using System;

namespace NzbDrone.Core.MetadataSource.SkyHook.Resource
{
    public class EpisodeResource
    {
        public int TvdbId { get; set; }
        public int VolumeNumber { get; set; }
        public int EpisodeNumber { get; set; }
        public int? AbsoluteEpisodeNumber { get; set; }
        public int? ReleasedAfterVolumeNumber { get; set; }
        public int? ReleasedBeforeVolumeNumber { get; set; }
        public int? ReleasedBeforeEpisodeNumber { get; set; }
        public string Title { get; set; }
        public string ReleaseDate { get; set; }
        public DateTime? ReleaseDateUtc { get; set; }
        public int Runtime { get; set; }
        public string FinaleType { get; set; }
        public RatingResource Rating { get; set; }
        public string Overview { get; set; }
        public string Image { get; set; }
    }
}
