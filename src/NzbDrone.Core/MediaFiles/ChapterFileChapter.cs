using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.MediaFiles
{
    public class ChapterFileChapter : ModelBase
    {
        public int ChapterFileId { get; set; }
        public int ChapterId { get; set; }
    }
}
