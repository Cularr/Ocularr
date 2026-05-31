using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class WorkFileDeletedEvent : IEvent
    {
        public WorkFile WorkFile { get; private set; }
        public DeleteMediaFileReason Reason { get; private set; }

        public WorkFileDeletedEvent(WorkFile workFile, DeleteMediaFileReason reason)
        {
            WorkFile = workFile;
            Reason = reason;
        }
    }
}
