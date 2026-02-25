using NzbDrone.Core.Statistics;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Statistics;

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
            NovelSeriesCount = model.NovelSeriesCount,
            VolumeCount = model.VolumeCount,
            CompletedVolumeCount = model.CompletedVolumeCount,
            TotalChapterCount = model.TotalChapterCount,
            MonitoredChapterCount = model.MonitoredChapterCount,
            DownloadedChapterCount = model.DownloadedChapterCount,
            MissingChapterCount = model.MissingChapterCount,
            UnreleasedChapterCount = model.UnreleasedChapterCount,
            ChapterFileCount = model.ChapterFileCount,
            SizeOnDisk = model.SizeOnDisk,
            QualityProfileStatistics = model.QualityProfileStatistics.ConvertAll(QualityProfileStatisticsResourceMapper.MapToResource),
            QualityStatistics = model.QualityStatistics.ConvertAll(QualityStatisticsResourceMapper.MapToResource),
            TagStatistics = model.TagStatistics.ConvertAll(TagStatisticsResourceMapper.MapToResource)
        };
    }
}
