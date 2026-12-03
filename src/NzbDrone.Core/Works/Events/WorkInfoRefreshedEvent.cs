using System.Collections.Generic;
using System.Collections.ObjectModel;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Works.Events
{
    public class WorkInfoRefreshedEvent : IEvent
    {
        public Series Series { get; set; }
        public ReadOnlyCollection<Work> Added { get; private set; }
        public ReadOnlyCollection<Work> Updated { get; private set; }
        public ReadOnlyCollection<Work> Removed { get; private set; }

        public WorkInfoRefreshedEvent(Series series, IList<Work> added, IList<Work> updated, IList<Work> removed)
        {
            Series = series;
            Added = new ReadOnlyCollection<Work>(added);
            Updated = new ReadOnlyCollection<Work>(updated);
            Removed = new ReadOnlyCollection<Work>(removed);
        }
    }
}
