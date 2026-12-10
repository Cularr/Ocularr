using System;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Comic
{
    public class MonitoringOptions : IEmbeddedDocument
    {
        public bool IgnoreChaptersWithFiles { get; set; }
        public bool IgnoreChaptersWithoutFiles { get; set; }
        public MonitorTypes Monitor { get; set; }
    }

    public enum MonitorTypes
    {
        Unknown,
        All,
        Future,
        Missing,
        Existing,
        FirstVolume,
        LastVolume,

        [Obsolete]
        LatestVolume,

        Pilot,
        Recent,
        MonitorSpecials,
        UnmonitorSpecials,
        None,
        Skip,
        UnmonitorHiddenEditions
    }

    public enum NewItemMonitorTypes
    {
        All,
        None,
        InEdition
    }
}
