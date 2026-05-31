using System.Collections.Generic;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.IndexerSearch
{
    public class ChapterSearchGroup
    {
        public int SeriesId { get; set; }
        public Work Volume { get; set; }
        public List<Work> Works { get; set; }
    }
}
