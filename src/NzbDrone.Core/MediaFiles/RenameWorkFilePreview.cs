using System.Collections.Generic;

namespace NzbDrone.Core.MediaFiles
{
    public class RenameWorkFilePreview
    {
        public int SeriesId { get; set; }
        public int? VolumeNumber { get; set; }
        public List<decimal> ChapterNumbers { get; set; }
        public int WorkFileId { get; set; }
        public string ExistingPath { get; set; }
        public string NewPath { get; set; }
    }
}
