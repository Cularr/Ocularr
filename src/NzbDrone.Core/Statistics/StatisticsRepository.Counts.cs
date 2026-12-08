using Dapper;

namespace NzbDrone.Core.Statistics;

public partial class StatisticsRepository
{
    private class SeriesFilter
    {
        public string Condition { get; set; }
        public DynamicParameters Parameters { get; set; }
    }

    private class SeriesCounts
    {
        public int SeriesCount { get; set; }
        public int MonitoredSeriesCount { get; set; }
        public int OngoingSeriesCount { get; set; }
        public int CompletedPublicationSeriesCount { get; set; }
        public int CancelledSeriesCount { get; set; }
        public int HiatusSeriesCount { get; set; }
        public int UpcomingSeriesCount { get; set; }
        public int DeletedSeriesCount { get; set; }
        public int UnknownStatusSeriesCount { get; set; }
        public int UnknownSeriesCount { get; set; }
        public int MangaSeriesCount { get; set; }
        public int ManhwaSeriesCount { get; set; }
        public int ManhuaSeriesCount { get; set; }
        public int ComicSeriesCount { get; set; }
        public int DoujinshiSeriesCount { get; set; }
        public int OneShotSeriesCount { get; set; }
        public int MagazineSeriesCount { get; set; }
    }

    private class CompletedSeriesCounts
    {
        public int CompletedSeriesCount { get; set; }
    }

    private class WorkKindCounts
    {
        public bool IsIssue { get; set; }
        public int TotalCount { get; set; }
        public int MonitoredCount { get; set; }
        public int DownloadedCount { get; set; }
        public int MissingCount { get; set; }
        public int UnreleasedCount { get; set; }
    }

    private class WorkFileCounts
    {
        public int WorkFileCount { get; set; }
        public long SizeOnDisk { get; set; }
        public int VolumeFileCount { get; set; }
        public long VolumeSizeOnDisk { get; set; }
        public int ChapterFileCount { get; set; }
        public long ChapterSizeOnDisk { get; set; }
        public int IssueFileCount { get; set; }
        public long IssueSizeOnDisk { get; set; }
        public int MagazineFileCount { get; set; }
        public long MagazineSizeOnDisk { get; set; }
    }

    private class WorksWithFilesCounts
    {
        public int VolumesWithFilesCount { get; set; }
        public int ChaptersWithFilesCount { get; set; }
        public int IssuesWithFilesCount { get; set; }
        public int MagazinesWithFilesCount { get; set; }
    }

    private class QualityProfileCounts
    {
        public int QualityProfileId { get; set; }
        public string Name { get; set; }
        public int SeriesCount { get; set; }
    }

    private class QualityProfileFileCounts
    {
        public int QualityProfileId { get; set; }
        public int WorkFileCount { get; set; }
        public long SizeOnDisk { get; set; }
    }

    private class QualityCounts
    {
        public int QualityId { get; set; }
        public int WorkFileCount { get; set; }
        public long SizeOnDisk { get; set; }
    }

    private class TagCounts
    {
        public int TagId { get; set; }
        public string Label { get; set; }
        public int SeriesCount { get; set; }
    }

    private class TagFileCounts
    {
        public int TagId { get; set; }
        public int WorkFileCount { get; set; }
        public long SizeOnDisk { get; set; }
    }
}
