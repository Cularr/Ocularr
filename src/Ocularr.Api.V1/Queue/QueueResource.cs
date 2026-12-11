using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Queue;
using Ocularr.Api.V1.CustomFormats;
using Ocularr.Api.V1.Series;
using Ocularr.Api.V1.Works;
using Ocularr.Http.REST;

namespace Ocularr.Api.V1.Queue
{
    public class QueueResource : RestResource
    {
        public int? SeriesId { get; set; }
        public IEnumerable<int> WorkIds { get; set; } = [];
        public List<int> VolumeWorkIds { get; set; } = [];
        public List<QueueVolumeResource> Volumes { get; set; } = [];
        public SeriesResource? Series { get; set; }
        public List<WorkResource>? Works { get; set; }
        public List<Language> Languages { get; set; } = [];
        public QualityModel Quality { get; set; } = new(NzbDrone.Core.Qualities.Quality.Unknown);
        public List<CustomFormatResource> CustomFormats { get; set; } = [];
        public int CustomFormatScore { get; set; }
        public decimal Size { get; set; }
        public string? Title { get; set; }
        public decimal SizeLeft { get; set; }
        public TimeSpan? TimeLeft { get; set; }
        public DateTime? EstimatedCompletionTime { get; set; }
        public DateTime? Added { get; set; }
        public QueueStatus Status { get; set; }
        public TrackedDownloadStatus? TrackedDownloadStatus { get; set; }
        public TrackedDownloadState? TrackedDownloadState { get; set; }
        public List<TrackedDownloadStatusMessage>? StatusMessages { get; set; }
        public string? ErrorMessage { get; set; }
        public string? DownloadId { get; set; }
        public DownloadProtocol Protocol { get; set; }
        public string? DownloadClient { get; set; }
        public bool DownloadClientHasPostImportCategory { get; set; }
        public string? Indexer { get; set; }
        public string? OutputPath { get; set; }
        public int ChaptersWithFilesCount { get; set; }
        public bool IsFullVolume { get; set; }
        public bool IsChapterPart { get; set; }
        public int? ChapterPart { get; set; }
        public int? ChapterPartTotal { get; set; }
    }

    public static class QueueResourceMapper
    {
        public static QueueResource ToResource(this NzbDrone.Core.Queue.Queue model, bool includeSeries, bool includeWorks)
        {
            var customFormats = model.RemoteWork?.CustomFormats;
            var customFormatScore = model.Series?.QualityProfile?.Value?.CalculateCustomFormatScore(customFormats) ?? 0;

            return new QueueResource
            {
                Id = model.Id,
                SeriesId = model.Series?.Id,
                WorkIds = model.Works?.Select(e => e.Id).ToList() ?? [],
                VolumeWorkIds = model.VolumeWorkIds,
                Volumes = model.Works?
                    .Where(e => e.VolumeNumber.HasValue)
                    .GroupBy(e => e.VolumeNumber!.Value)
                    .OrderBy(g => g.Key)
                    .Select(g => new QueueVolumeResource
                    {
                        VolumeNumber = g.Key,
                        WorkCount = g.Count(),
                        WorksWithFilesCount = g.Count(e => e.HasFile)
                    })
                    .ToList() ?? [],
                Series = includeSeries && model.Series != null ? model.Series.ToResource() : null,
                Works = includeWorks ? model.Works?.ToResource() : null,
                Languages = model.Languages,
                Quality = model.Quality,
                CustomFormats = customFormats?.ToResource(false) ?? [],
                CustomFormatScore = customFormatScore,
                Size = model.Size,
                Title = model.Title,
                SizeLeft = model.SizeLeft,
                TimeLeft = model.TimeLeft,
                EstimatedCompletionTime = model.EstimatedCompletionTime,
                Added = model.Added,
                Status = model.Status,
                TrackedDownloadStatus = model.TrackedDownloadStatus,
                TrackedDownloadState = model.TrackedDownloadState,
                StatusMessages = model.StatusMessages,
                ErrorMessage = model.ErrorMessage,
                DownloadId = model.DownloadId,
                Protocol = model.Protocol,
                DownloadClient = model.DownloadClient,
                DownloadClientHasPostImportCategory = model.DownloadClientHasPostImportCategory,
                Indexer = model.Indexer,
                OutputPath = model.OutputPath,
                ChaptersWithFilesCount = model.Works?.Count(e => e.HasFile) ?? 0,
                IsFullVolume = model.RemoteWork?.ParsedWorkInfo?.FullVolume ?? false,
                IsChapterPart = model.RemoteWork?.ChapterPartInfo?.IsChapterPart ?? false,
                ChapterPart = model.RemoteWork?.ChapterPartInfo?.ChapterPartNumber,
                ChapterPartTotal = model.RemoteWork?.ChapterPartInfo?.IsChapterPart == true ? model.RemoteWork.ChapterPartInfo.ChapterPartTotal : null
            };
        }

        public static List<QueueResource> ToResource(this IEnumerable<NzbDrone.Core.Queue.Queue> models, bool includeSeries, bool includeWorks)
        {
            return models.Select((m) => ToResource(m, includeSeries, includeWorks)).ToList();
        }
    }
}
