using System.Collections.Generic;

namespace NzbDrone.Core.MetadataSource.SkyHook.Resource
{
    public class ShowResource
    {
        public ShowResource()
        {
            Creators = new List<CreatorResource>();
            Genres = new List<string>();
            Images = new List<ImageResource>();
            Volumes = new List<VolumeResource>();
            Episodes = new List<EpisodeResource>();
        }

        public int TvdbId { get; set; }
        public string Title { get; set; }
        public string Overview { get; set; }

        // public string Language { get; set; }
        public string Slug { get; set; }
        public string FirstReleased { get; set; }
        public string LastReleased { get; set; }
        public int? TvRageId { get; set; }
        public int? TvMazeId { get; set; }
        public int? TmdbId { get; set; }
        public HashSet<int> MalIds { get; set; }
        public HashSet<int> AniListIds { get; set; }
        public string Status { get; set; }
        public int? Runtime { get; set; }
        public TimeOfDayResource TimeOfDay { get; set; }

        public List<string> Publishers { get; set; }
        public string ImdbId { get; set; }
        public string OriginalLanguage { get; set; }
        public string OriginalCountry { get; set; }

        public List<CreatorResource> Creators { get; set; }
        public List<string> Genres { get; set; }

        public string ContentRating { get; set; }

        public RatingResource Rating { get; set; }

        public List<ImageResource> Images { get; set; }
        public List<VolumeResource> Volumes { get; set; }
        public List<EpisodeResource> Episodes { get; set; }
    }
}
