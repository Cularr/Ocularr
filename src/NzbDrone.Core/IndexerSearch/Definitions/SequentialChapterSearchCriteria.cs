namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class SequentialChapterSearchCriteria : SearchCriteriaBase
    {
        public int AbsoluteChapterNumber { get; set; }
        public decimal ChapterNumber { get; set; }
        public int VolumeNumber { get; set; }
        public bool IsVolumeSearch { get; set; }

        public override string ToString()
        {
            return $"[{Series.Title} : V{VolumeNumber:00}C{ChapterNumber:00.##} ({AbsoluteChapterNumber:00})]";
        }
    }
}
