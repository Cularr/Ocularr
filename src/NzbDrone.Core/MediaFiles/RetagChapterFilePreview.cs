using System;
using System.Collections.Generic;

namespace NzbDrone.Core.MediaFiles
{
    public class RetagChapterFilePreview
    {
        public int SeriesId { get; set; }
        public int VolumeNumber { get; set; }
        public List<int> ChapterNumbers { get; set; }
        public int ChapterFileId { get; set; }
        public string Path { get; set; }
        public Dictionary<string, Tuple<string, string>> Changes { get; set; }
    }
}
