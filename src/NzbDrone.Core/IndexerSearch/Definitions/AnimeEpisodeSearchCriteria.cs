namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class AnimeEpisodeSearchCriteria : SearchCriteriaBase
    {
        public int AbsoluteEpisodeNumber { get; set; }
        public int EpisodeNumber { get; set; }
        public int VolumeNumber { get; set; }
        public bool IsVolumeSearch { get; set; }

        public override string ToString()
        {
            return $"[{Series.Title} : S{VolumeNumber:00}E{EpisodeNumber:00} ({AbsoluteEpisodeNumber:00})]";
        }
    }
}
