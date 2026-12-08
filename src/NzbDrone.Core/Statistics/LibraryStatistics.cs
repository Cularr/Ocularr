using System.Collections.Generic;

namespace NzbDrone.Core.Statistics;

public class LibraryStatistics
{
    public int SeriesCount { get; set; }
    public int MonitoredSeriesCount { get; set; }
    public int CompletedSeriesCount { get; set; }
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
    public int VolumeTotalCount { get; set; }
    public int VolumeMonitoredCount { get; set; }
    public int VolumeDownloadedCount { get; set; }
    public int VolumeMissingCount { get; set; }
    public int VolumeUnreleasedCount { get; set; }
    public int ChapterTotalCount { get; set; }
    public int ChapterMonitoredCount { get; set; }
    public int ChapterDownloadedCount { get; set; }
    public int ChapterMissingCount { get; set; }
    public int ChapterUnreleasedCount { get; set; }
    public int IssueTotalCount { get; set; }
    public int IssueMonitoredCount { get; set; }
    public int IssueDownloadedCount { get; set; }
    public int IssueMissingCount { get; set; }
    public int IssueUnreleasedCount { get; set; }
    public int MagazineTotalCount { get; set; }
    public int MagazineMonitoredCount { get; set; }
    public int MagazineDownloadedCount { get; set; }
    public int MagazineMissingCount { get; set; }
    public int MagazineUnreleasedCount { get; set; }
    public int WorkFileCount { get; set; }
    public long SizeOnDisk { get; set; }
    public int VolumeFileCount { get; set; }
    public long VolumeSizeOnDisk { get; set; }
    public int VolumesWithFilesCount { get; set; }
    public int ChapterFileCount { get; set; }
    public long ChapterSizeOnDisk { get; set; }
    public int ChaptersWithFilesCount { get; set; }
    public int IssueFileCount { get; set; }
    public long IssueSizeOnDisk { get; set; }
    public int IssuesWithFilesCount { get; set; }
    public int MagazineFileCount { get; set; }
    public long MagazineSizeOnDisk { get; set; }
    public int MagazinesWithFilesCount { get; set; }
    public List<QualityProfileStatistics> QualityProfileStatistics { get; set; }
    public List<QualityStatistics> QualityStatistics { get; set; }
    public List<TagStatistics> TagStatistics { get; set; }
}
