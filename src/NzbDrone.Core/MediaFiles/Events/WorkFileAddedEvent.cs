using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class WorkFileAddedEvent : IEvent
    {
        public WorkFile WorkFile { get; private set; }

        public WorkFileAddedEvent(WorkFile workFile)
        {
            WorkFile = workFile;
        }
    }
}
