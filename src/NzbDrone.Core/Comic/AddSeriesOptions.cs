using System.Collections.Generic;

namespace NzbDrone.Core.Comic
{
    public class AddSeriesOptions : MonitoringOptions
    {
        public bool SearchForMissingChapters { get; set; }
        public bool SearchForCutoffUnmetChapters { get; set; }
        public List<string> UnsortedFiles { get; set; } = new();
    }
}
