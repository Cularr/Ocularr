using NzbDrone.Common.Messaging;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class WorkFileRenamedEvent : IEvent
    {
        public Series Series { get; private set; }
        public WorkFile WorkFile { get; private set; }
        public string OriginalPath { get; private set; }
        public string OriginalRelativePath { get; private set; }

        public WorkFileRenamedEvent(Series series, WorkFile workFile, string originalPath, string originalRelativePath = null)
        {
            Series = series;
            WorkFile = workFile;
            OriginalPath = originalPath;
            OriginalRelativePath = originalRelativePath;
        }
    }
}
