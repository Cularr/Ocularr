namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class SingleChapterSearchCriteria : SearchCriteriaBase
    {
        public int ChapterNumber { get; set; }
        public int VolumeNumber { get; set; }

        public override string ToString()
        {
            return string.Format("[{0} : S{1:00}E{2:00}]", Series.Title, VolumeNumber, ChapterNumber);
        }
    }
}
