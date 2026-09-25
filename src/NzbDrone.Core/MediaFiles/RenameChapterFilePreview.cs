using System.Collections.Generic;

namespace NzbDrone.Core.MediaFiles
{
    public class RenameChapterFilePreview
    {
        public int SeriesId { get; set; }
        public int VolumeNumber { get; set; }
        public List<int> ChapterNumbers { get; set; }
        public int ChapterFileId { get; set; }
        public string ExistingPath { get; set; }
        public string NewPath { get; set; }
    }
}
