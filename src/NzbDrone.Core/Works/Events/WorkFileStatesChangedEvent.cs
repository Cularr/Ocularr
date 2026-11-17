using System.Collections.Generic;
using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Works.Events
{
    public class WorkFileStatesChangedEvent : IEvent
    {
        public List<int> SeriesIds { get; private set; }
        public List<Work> Works { get; private set; }

        public WorkFileStatesChangedEvent(List<int> seriesIds, List<Work> works)
        {
            SeriesIds = seriesIds;
            Works = works;
        }
    }
}
