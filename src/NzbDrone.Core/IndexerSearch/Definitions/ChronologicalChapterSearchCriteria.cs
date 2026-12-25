using System;

namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class ChronologicalChapterSearchCriteria : SearchCriteriaBase
    {
        public DateTime ReleaseDate { get; set; }
        public int Year { get; set; }

        public override string ToString()
        {
            return string.Format("[{0} : {1:yyyy-MM-dd}]", Series.Title, ReleaseDate);
        }
    }
}
