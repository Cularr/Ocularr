namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class SequentialVolumeSearchCriteria : SearchCriteriaBase
    {
        public int VolumeNumber { get; set; }

        public override string ToString()
        {
            return $"[{Series.Title} : V{VolumeNumber:00}]";
        }
    }
}
