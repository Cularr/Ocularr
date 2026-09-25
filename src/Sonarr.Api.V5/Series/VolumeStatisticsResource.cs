using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.SeriesStats;

namespace Sonarr.Api.V5.Series;

public class VolumeStatisticsResource
{
    public DateTime? NextReleasing { get; set; }
    public DateTime? PreviousReleasing { get; set; }
    public int ChapterFileCount { get; set; }
    public int ChapterCount { get; set; }
    public int TotalChapterCount { get; set; }
    public int MonitoredChapterCount { get; set; }
    public long SizeOnDisk { get; set; }
    public List<string>? ReleaseGroups { get; set; }
    public List<ReleaseType>? ReleaseTypes { get; set; }
    public List<Quality>? ChapterFileQualities { get; set; }

    public decimal PercentOfChapters
    {
        get
        {
            if (ChapterCount == 0)
            {
                return 0;
            }

            return (decimal)ChapterFileCount / (decimal)ChapterCount * 100;
        }
    }
}

public static class VolumeStatisticsResourceMapper
{
    public static VolumeStatisticsResource ToResource(this VolumeStatistics model)
    {
        return new VolumeStatisticsResource
        {
            NextReleasing = model.NextReleasing,
            PreviousReleasing = model.PreviousReleasing,
            ChapterFileCount = model.ChapterFileCount,
            ChapterCount = model.ChapterCount,
            TotalChapterCount = model.TotalChapterCount,
            MonitoredChapterCount = model.MonitoredChapterCount,
            SizeOnDisk = model.SizeOnDisk,
            ReleaseGroups = model.ReleaseGroups,
            ReleaseTypes = model.ReleaseTypes,
            ChapterFileQualities = model.ChapterFileQualities
        };
    }
}
