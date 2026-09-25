using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class ChapterFileAddedEvent : IEvent
    {
        public ChapterFile ChapterFile { get; private set; }

        public ChapterFileAddedEvent(ChapterFile chapterFile)
        {
            ChapterFile = chapterFile;
        }
    }
}
