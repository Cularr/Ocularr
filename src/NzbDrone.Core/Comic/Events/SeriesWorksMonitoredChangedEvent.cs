using System.Collections.Generic;
using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Comic.Events
{
    public class SeriesWorksMonitoredChangedEvent : IEvent
    {
        public List<int> SeriesIds { get; private set; }

        public SeriesWorksMonitoredChangedEvent(List<int> seriesIds)
        {
            SeriesIds = seriesIds;
        }
    }
}
