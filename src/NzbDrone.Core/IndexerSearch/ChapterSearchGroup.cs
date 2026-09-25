using System.Collections.Generic;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.IndexerSearch
{
    public class ChapterSearchGroup
    {
        public int SeriesId { get; set; }
        public int VolumeNumber { get; set; }
        public List<Chapter> Chapters { get; set; }
    }
}
