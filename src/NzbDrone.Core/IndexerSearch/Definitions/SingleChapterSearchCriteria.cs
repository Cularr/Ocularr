namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class SingleChapterSearchCriteria : SearchCriteriaBase
    {
        public decimal ChapterNumber { get; set; }
        public int VolumeNumber { get; set; }

        public override string ToString()
        {
            return string.Format("[{0} : V{1:00}C{2:00.##}]", Series.Title, VolumeNumber, ChapterNumber);
        }
    }
}
