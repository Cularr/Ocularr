using System.Collections.Generic;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Organizer
{
    public class SampleResult
    {
        public string FileName { get; set; }
        public Series Series { get; set; }
        public List<Chapter> Chapters { get; set; }
        public ChapterFile ChapterFile { get; set; }
    }
}
