using System.Collections.Generic;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Identification
{
    public class IdentificationConfig
    {
        public Series OverrideSeries { get; set; }
        public bool ForImport { get; set; }
        public EvidencePurpose Purpose { get; set; }
        public List<string> Names { get; set; } = new();
    }
}
