using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.SeriesStats;

namespace Ocularr.Api.V1.Series;

public class SeriesStatisticsResource
{
    public int VolumeCount { get; set; }
    public int WorkFileCount { get; set; }
    public int FileCount { get; set; }
    public int ChapterCount { get; set; }
    public int EditionChapterCount { get; set; }
    public int EditionWorkFileCount { get; set; }
    public int HiddenEditionsMonitored { get; set; }
    public int TotalChapterCount { get; set; }
    public int MonitoredChapterCount { get; set; }
    public long SizeOnDisk { get; set; }
    public List<string>? ReleaseGroups { get; set; }
    public List<ReleaseType>? ReleaseTypes { get; set; }
    public List<Quality>? WorkFileQualities { get; set; }

    public decimal PercentOfChapters
    {
        get
        {
            if (ChapterCount == 0)
            {
                return 0;
            }

            return (decimal)WorkFileCount / (decimal)ChapterCount * 100;
        }
    }
}

public static class SeriesStatisticsResourceMapper
{
    public static SeriesStatisticsResource ToResource(this SeriesStatistics model, List<VolumeResource>? volumes)
    {
        return new SeriesStatisticsResource
        {
            VolumeCount = volumes?.Count(s => s.VolumeNumber > 0) ?? 0,
            WorkFileCount = model.WorkFileCount,
            FileCount = model.FileCount,
            ChapterCount = model.ChapterCount,
            EditionChapterCount = model.EditionChapterCount,
            EditionWorkFileCount = model.EditionWorkFileCount,
            HiddenEditionsMonitored = model.HiddenEditionsMonitored,
            TotalChapterCount = model.TotalChapterCount,
            MonitoredChapterCount = model.MonitoredChapterCount,
            SizeOnDisk = model.SizeOnDisk,
            ReleaseGroups = model.ReleaseGroups,
            ReleaseTypes = model.ReleaseTypes,
            WorkFileQualities = model.WorkFileQualities
        };
    }
}
