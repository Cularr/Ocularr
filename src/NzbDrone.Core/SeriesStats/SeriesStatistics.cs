using System;
using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.SeriesStats
{
    public class SeriesStatistics : ResultSet
    {
        public int SeriesId { get; set; }
        public DateTime? NextReleasing { get; set; }
        public DateTime? PreviousReleasing { get; set; }
        public DateTime? LastReleased { get; set; }
        public int WorkFileCount { get; set; }
        public int FileCount { get; set; }
        public int ChapterCount { get; set; }
        public int EditionChapterCount { get; set; }
        public int EditionWorkFileCount { get; set; }
        public int HiddenEditionsMonitored { get; set; }
        public int TotalChapterCount { get; set; }
        public int MonitoredChapterCount { get; set; }
        public long SizeOnDisk { get; set; }
        public List<string> ReleaseGroups { get; set; }
        public List<ReleaseType> ReleaseTypes { get; set; }
        public List<Quality> WorkFileQualities { get; set; }
        public List<VolumeStatistics> VolumeStatistics { get; set; }
    }
}
