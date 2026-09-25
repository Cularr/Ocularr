using NzbDrone.Common.Messaging;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class ChapterFileRenamedEvent : IEvent
    {
        public Series Series { get; private set; }
        public ChapterFile ChapterFile { get; private set; }
        public string OriginalPath { get; private set; }

        public ChapterFileRenamedEvent(Series series, ChapterFile chapterFile, string originalPath)
        {
            Series = series;
            ChapterFile = chapterFile;
            OriginalPath = originalPath;
        }
    }
}
