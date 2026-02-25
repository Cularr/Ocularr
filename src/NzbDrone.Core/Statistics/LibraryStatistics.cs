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
    public int NovelSeriesCount { get; set; }
    public int VolumeCount { get; set; }
    public int CompletedVolumeCount { get; set; }
    public int TotalChapterCount { get; set; }
    public int MonitoredChapterCount { get; set; }
    public int DownloadedChapterCount { get; set; }
    public int MissingChapterCount { get; set; }
    public int UnreleasedChapterCount { get; set; }
    public int ChapterFileCount { get; set; }
    public long SizeOnDisk { get; set; }
    public List<QualityProfileStatistics> QualityProfileStatistics { get; set; }
    public List<QualityStatistics> QualityStatistics { get; set; }
    public List<TagStatistics> TagStatistics { get; set; }
}
