using System.Collections.Generic;
using System.Collections.ObjectModel;
using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Comic.Events
{
    public class ChapterInfoRefreshedEvent : IEvent
    {
        public Series Series { get; set; }
        public ReadOnlyCollection<Chapter> Added { get; private set; }
        public ReadOnlyCollection<Chapter> Updated { get; private set; }
        public ReadOnlyCollection<Chapter> Removed { get; private set; }

        public ChapterInfoRefreshedEvent(Series series, IList<Chapter> added, IList<Chapter> updated, IList<Chapter> removed)
        {
            Series = series;
            Added = new ReadOnlyCollection<Chapter>(added);
            Updated = new ReadOnlyCollection<Chapter>(updated);
            Removed = new ReadOnlyCollection<Chapter>(removed);
        }
    }
}
