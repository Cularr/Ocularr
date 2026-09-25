using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class ChapterFileDeletedEvent : IEvent
    {
        public ChapterFile ChapterFile { get; private set; }
        public DeleteMediaFileReason Reason { get; private set; }

        public ChapterFileDeletedEvent(ChapterFile chapterFile, DeleteMediaFileReason reason)
        {
            ChapterFile = chapterFile;
            Reason = reason;
        }
    }
}
