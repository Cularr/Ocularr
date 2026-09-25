using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Comic.Events
{
    public class SeriesEditedEvent : IEvent
    {
        public Series Series { get; private set; }
        public Series OldSeries { get; private set; }
        public bool ChaptersChanged { get; private set; }

        public SeriesEditedEvent(Series series, Series oldSeries, bool chaptersChanged = false)
        {
            Series = series;
            OldSeries = oldSeries;
            ChaptersChanged = chaptersChanged;
        }
    }
}
