using NzbDrone.Core.Statistics;
using Ocularr.Http.REST;

namespace Ocularr.Api.V1.Statistics;

public class StatisticsResource : RestResource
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
    public required List<QualityProfileStatisticsResource> QualityProfileStatistics { get; set; }
    public required List<QualityStatisticsResource> QualityStatistics { get; set; }
    public required List<TagStatisticsResource> TagStatistics { get; set; }
}

public static class StatisticsResourceMapper
{
    public static StatisticsResource MapToResource(this LibraryStatistics model)
    {
        return new StatisticsResource
        {
            SeriesCount = model.SeriesCount,
            MonitoredSeriesCount = model.MonitoredSeriesCount,
            CompletedSeriesCount = model.CompletedSeriesCount,
            OngoingSeriesCount = model.OngoingSeriesCount,
            CompletedPublicationSeriesCount = model.CompletedPublicationSeriesCount,
            CancelledSeriesCount = model.CancelledSeriesCount,
            HiatusSeriesCount = model.HiatusSeriesCount,
            UpcomingSeriesCount = model.UpcomingSeriesCount,
            DeletedSeriesCount = model.DeletedSeriesCount,
            UnknownStatusSeriesCount = model.UnknownStatusSeriesCount,
            UnknownSeriesCount = model.UnknownSeriesCount,
            MangaSeriesCount = model.MangaSeriesCount,
            ManhwaSeriesCount = model.ManhwaSeriesCount,
            ManhuaSeriesCount = model.ManhuaSeriesCount,
            ComicSeriesCount = model.ComicSeriesCount,
            DoujinshiSeriesCount = model.DoujinshiSeriesCount,
            OneShotSeriesCount = model.OneShotSeriesCount,
            MagazineSeriesCount = model.MagazineSeriesCount,
            VolumeTotalCount = model.VolumeTotalCount,
            VolumeMonitoredCount = model.VolumeMonitoredCount,
            VolumeDownloadedCount = model.VolumeDownloadedCount,
            VolumeMissingCount = model.VolumeMissingCount,
            VolumeUnreleasedCount = model.VolumeUnreleasedCount,
            ChapterTotalCount = model.ChapterTotalCount,
            ChapterMonitoredCount = model.ChapterMonitoredCount,
            ChapterDownloadedCount = model.ChapterDownloadedCount,
            ChapterMissingCount = model.ChapterMissingCount,
            ChapterUnreleasedCount = model.ChapterUnreleasedCount,
            IssueTotalCount = model.IssueTotalCount,
            IssueMonitoredCount = model.IssueMonitoredCount,
            IssueDownloadedCount = model.IssueDownloadedCount,
            IssueMissingCount = model.IssueMissingCount,
            IssueUnreleasedCount = model.IssueUnreleasedCount,
            MagazineTotalCount = model.MagazineTotalCount,
            MagazineMonitoredCount = model.MagazineMonitoredCount,
            MagazineDownloadedCount = model.MagazineDownloadedCount,
            MagazineMissingCount = model.MagazineMissingCount,
            MagazineUnreleasedCount = model.MagazineUnreleasedCount,
            WorkFileCount = model.WorkFileCount,
            SizeOnDisk = model.SizeOnDisk,
            VolumeFileCount = model.VolumeFileCount,
            VolumeSizeOnDisk = model.VolumeSizeOnDisk,
            VolumesWithFilesCount = model.VolumesWithFilesCount,
            ChapterFileCount = model.ChapterFileCount,
            ChapterSizeOnDisk = model.ChapterSizeOnDisk,
            ChaptersWithFilesCount = model.ChaptersWithFilesCount,
            IssueFileCount = model.IssueFileCount,
            IssueSizeOnDisk = model.IssueSizeOnDisk,
            IssuesWithFilesCount = model.IssuesWithFilesCount,
            MagazineFileCount = model.MagazineFileCount,
            MagazineSizeOnDisk = model.MagazineSizeOnDisk,
            MagazinesWithFilesCount = model.MagazinesWithFilesCount,
            QualityProfileStatistics = model.QualityProfileStatistics.ConvertAll(QualityProfileStatisticsResourceMapper.MapToResource),
            QualityStatistics = model.QualityStatistics.ConvertAll(QualityStatisticsResourceMapper.MapToResource),
            TagStatistics = model.TagStatistics.ConvertAll(TagStatisticsResourceMapper.MapToResource)
        };
    }
}
