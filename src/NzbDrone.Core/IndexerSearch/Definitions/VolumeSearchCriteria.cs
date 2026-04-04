namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class VolumeSearchCriteria : SearchCriteriaBase
    {
        public int VolumeNumber { get; set; }

        public override string ToString()
        {
            return string.Format("[{0} : V{1:00}]", Series.Title, VolumeNumber);
        }
    }
}
