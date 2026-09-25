using System.Collections.Generic;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class SeriesRenamedEvent : IEvent
    {
        public Series Series { get; private set; }
        public List<RenamedChapterFile> RenamedFiles { get; private set; }

        public SeriesRenamedEvent(Series series, List<RenamedChapterFile> renamedFiles)
        {
            Series = series;
            RenamedFiles = renamedFiles;
        }
    }
}
