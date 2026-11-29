using System.Collections.Generic;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaCover
{
    public class WorkCoversUpdatedEvent : IEvent
    {
        public Series Series { get; set; }
        public List<Work> Works { get; set; }

        public WorkCoversUpdatedEvent(Series series, List<Work> works)
        {
            Series = series;
            Works = works;
        }
    }
}
