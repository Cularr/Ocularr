using NzbDrone.Common.Messaging;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class ChapterFolderCreatedEvent : IEvent
    {
        public Series Series { get; private set; }
        public WorkFile WorkFile { get; private set; }
        public string SeriesFolder { get; set; }
        public string VolumeFolder { get; set; }
        public string ChapterFolder { get; set; }

        public ChapterFolderCreatedEvent(Series series, WorkFile workFile)
        {
            Series = series;
            WorkFile = workFile;
        }
    }
}
