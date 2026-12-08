using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.SeriesStats
{
    public class VolumeStatistics : ResultSet
    {
        public int SeriesId { get; set; }
        public int WorkId { get; set; }
        public int VolumeNumber { get; set; }
        public string NextReleasingString { get; set; }
        public string PreviousReleasingString { get; set; }
        public string LastReleasedString { get; set; }
        public int WorkFileCount { get; set; }
        public int FileCount { get; set; }
        public int ChapterCount { get; set; }
        public int EditionChapterCount { get; set; }
        public int EditionWorkFileCount { get; set; }
        public int AvailableChapterCount { get; set; }
        public int TotalChapterCount { get; set; }
        public int MonitoredChapterCount { get; set; }
        public long SizeOnDisk { get; set; }
        public string ReleaseGroupsString { get; set; }
        public string ReleaseTypesString { get; set; }
        public string WorkFileQualitiesString { get; set; }

        public DateTime? NextReleasing
        {
            get
            {
                DateTime nextReleasing;

                try
                {
                    if (!DateTime.TryParse(NextReleasingString, DateTimeFormatInfo.InvariantInfo, DateTimeStyles.AssumeUniversal, out nextReleasing))
                    {
                        return null;
                    }
                }
                catch (ArgumentOutOfRangeException)
                {
                    // GHI 3518: Can throw on mono (6.x?) despite being a Try*
                    return null;
                }

                return nextReleasing;
            }
        }

        public DateTime? PreviousReleasing
        {
            get
            {
                DateTime previousReleasing;

                try
                {
                    if (!DateTime.TryParse(PreviousReleasingString, DateTimeFormatInfo.InvariantInfo, DateTimeStyles.AssumeUniversal, out previousReleasing))
                    {
                        return null;
                    }
                }
                catch (ArgumentOutOfRangeException)
                {
                    // GHI 3518: Can throw on mono (6.x?) despite being a Try*
                    return null;
                }

                return previousReleasing;
            }
        }

        public DateTime? LastReleased
        {
            get
            {
                DateTime lastReleased;

                try
                {
                    if (!DateTime.TryParse(LastReleasedString, DateTimeFormatInfo.InvariantInfo, DateTimeStyles.AssumeUniversal, out lastReleased))
                    {
                        return null;
                    }
                }
                catch (ArgumentOutOfRangeException)
                {
                    // GHI 3518: Can throw on mono (6.x?) despite being a Try*
                    return null;
                }

                return lastReleased;
            }
        }

        public List<string> ReleaseGroups
        {
            get
            {
                var releasegroups = new List<string>();

                if (ReleaseGroupsString.IsNotNullOrWhiteSpace())
                {
                    releasegroups = ReleaseGroupsString
                        .Split('|')
                        .Distinct()
                        .Where(rg => rg.IsNotNullOrWhiteSpace())
                        .OrderBy(rg => rg)
                        .ToList();
                }

                return releasegroups;
            }
        }

        public List<ReleaseType> ReleaseTypes
        {
            get
            {
                if (ReleaseTypesString.IsNullOrWhiteSpace())
                {
                    return [];
                }

                return ReleaseTypesString
                    .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(int.Parse)
                    .Distinct()
                    .Where(type => Enum.IsDefined(typeof(ReleaseType), type))
                    .Select(type => (ReleaseType)type)
                    .ToList();
            }
        }

        public List<Quality> WorkFileQualities
        {
            get
            {
                if (WorkFileQualitiesString.IsNullOrWhiteSpace())
                {
                    return new List<Quality>();
                }

                return WorkFileQualitiesString
                    .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(int.Parse)
                    .Distinct()
                    .Select(Quality.FindById)
                    .ToList();
            }
        }
    }
}
