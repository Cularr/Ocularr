using System;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Works
{
    public class WorkLink : ModelBase
    {
        public int SeriesId { get; set; }
        public int WorkId { get; set; }
        public bool Monitored { get; set; }
        public int? VolumeNumber { get; set; }
        public int? AbsoluteNumber { get; set; }
        public bool InEdition { get; set; } = true;
        public bool InMonitoredEdition { get; set; } = true;
        public DateTime? LastSearchTime { get; set; }
        public DateTime Added { get; set; }

        public static Work Apply(Work work, WorkLink link)
        {
            if (work != null && link != null)
            {
                work.SeriesId = link.SeriesId;
                work.Monitored = link.Monitored;
                work.VolumeNumber = link.VolumeNumber;
                work.AbsoluteNumber = link.AbsoluteNumber;
                work.InEdition = link.InEdition;
                work.InMonitoredEdition = link.InMonitoredEdition;
                work.LastSearchTime = link.LastSearchTime;
                work.Added = link.Added;
            }

            return work;
        }
    }
}
