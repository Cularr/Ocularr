namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class SequentialChapterSearchCriteria : SearchCriteriaBase
    {
        public int AbsoluteChapterNumber { get; set; }
        public int ChapterNumber { get; set; }
        public int VolumeNumber { get; set; }
        public bool IsVolumeSearch { get; set; }

        public override string ToString()
        {
            return $"[{Series.Title} : S{VolumeNumber:00}E{ChapterNumber:00} ({AbsoluteChapterNumber:00})]";
        }
    }
}
