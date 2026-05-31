using System;
using System.Collections.Generic;

namespace NzbDrone.Core.MediaFiles
{
    public class RetagWorkFilePreview
    {
        public int SeriesId { get; set; }
        public int? VolumeNumber { get; set; }
        public List<decimal> ChapterNumbers { get; set; }
        public int WorkFileId { get; set; }
        public string Path { get; set; }
        public Dictionary<string, Tuple<string, string>> Changes { get; set; }
    }
}
