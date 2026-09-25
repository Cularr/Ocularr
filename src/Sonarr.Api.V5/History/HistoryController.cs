using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using Sonarr.Api.V5.Chapters;
using Sonarr.Api.V5.Series;
using Sonarr.Http;
using Sonarr.Http.Extensions;

namespace Sonarr.Api.V5.History;

[V5ApiController]
public class HistoryController : Controller
{
    private readonly IHistoryService _historyService;
    private readonly ICustomFormatCalculationService _formatCalculator;
    private readonly IUpgradableSpecification _upgradableSpecification;
    private readonly IFailedDownloadService _failedDownloadService;
    private readonly ISeriesService _seriesService;
    private readonly IChapterService _chapterService;

    public HistoryController(IHistoryService historyService,
                         ICustomFormatCalculationService formatCalculator,
                         IUpgradableSpecification upgradableSpecification,
                         IFailedDownloadService failedDownloadService,
                         ISeriesService seriesService,
                         IChapterService chapterService)
    {
        _historyService = historyService;
        _formatCalculator = formatCalculator;
        _upgradableSpecification = upgradableSpecification;
        _failedDownloadService = failedDownloadService;
        _seriesService = seriesService;
        _chapterService = chapterService;
    }

    protected HistoryResource MapToResource(ChapterHistory model, bool includeSeries, bool includeChapter)
    {
        var resource = model.ToResource(_formatCalculator);

        if (includeSeries)
        {
            resource.Series = model.Series.ToResource();
        }

        if (includeChapter)
        {
            resource.Chapter = model.Chapter.ToResource();
        }

        if (model.Series != null)
        {
            resource.QualityCutoffNotMet = _upgradableSpecification.QualityCutoffNotMet(model.Series.QualityProfile.Value, model.Quality);
        }

        return resource;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<PagingResource<HistoryResource>> GetHistory([FromQuery] PagingRequestResource paging, [FromQuery(Name = "eventType")] int[]? eventTypes, int? chapterId, string? downloadId, [FromQuery] int[]? seriesIds = null, [FromQuery] int[]? languages = null, [FromQuery] int[]? quality = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var pagingResource = new PagingResource<HistoryResource>(paging);
        var pagingSpec = pagingResource.MapToPagingSpec<HistoryResource, ChapterHistory>(
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "date",
                "series.sortTitle",
                "quality"
            },
            "date",
            SortDirection.Descending);

        if (eventTypes != null && eventTypes.Any())
        {
            pagingSpec.FilterExpressions.Add(v => eventTypes.Contains((int)v.EventType));
        }

        if (chapterId.HasValue)
        {
            pagingSpec.FilterExpressions.Add(h => h.ChapterId == chapterId);
        }

        if (downloadId.IsNotNullOrWhiteSpace())
        {
            pagingSpec.FilterExpressions.Add(h => h.DownloadId == downloadId);
        }

        if (seriesIds != null && seriesIds.Any())
        {
            pagingSpec.FilterExpressions.Add(h => seriesIds.Contains(h.SeriesId));
        }

        var includeSeries = includeSubresources.Contains(HistorySubresource.Series);
        var includeChapter = includeSubresources.Contains(HistorySubresource.Chapter);

        return TypedResults.Ok(pagingSpec.ApplyToPage(h => _historyService.Paged(pagingSpec, languages, quality), h => MapToResource(h, includeSeries, includeChapter)));
    }

    [HttpGet("since")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetHistorySince(DateTime date, ChapterHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var includeSeries = includeSubresources.Contains(HistorySubresource.Series);
        var includeChapter = includeSubresources.Contains(HistorySubresource.Chapter);

        return TypedResults.Ok(_historyService.Since(date, eventType).Select(h => MapToResource(h, includeSeries, includeChapter)).ToList());
    }

    [HttpGet("series")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetSeriesHistory(int seriesId, ChapterHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var series = _seriesService.GetSeries(seriesId);
        var includeSeries = includeSubresources.Contains(HistorySubresource.Series);
        var includeChapter = includeSubresources.Contains(HistorySubresource.Chapter);

        return TypedResults.Ok(_historyService.GetBySeries(seriesId, eventType).Select(h =>
        {
            h.Series = series;

            return MapToResource(h, includeSeries, includeChapter);
        }).ToList());
    }

    [HttpGet("volume")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetVolumeHistory(int seriesId, int volumeNumber, ChapterHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var series = _seriesService.GetSeries(seriesId);
        var includeSeries = includeSubresources.Contains(HistorySubresource.Series);
        var includeChapter = includeSubresources.Contains(HistorySubresource.Chapter);

        return TypedResults.Ok(_historyService.GetByVolume(seriesId, volumeNumber, eventType).Select(h =>
        {
            h.Series = series;

            return MapToResource(h, includeSeries, includeChapter);
        }).ToList());
    }

    [HttpGet("chapter")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetChapterHistory(int chapterId, ChapterHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var chapter = _chapterService.GetChapter(chapterId);
        var series = _seriesService.GetSeries(chapter.SeriesId);
        var includeSeries = includeSubresources.Contains(HistorySubresource.Series);
        var includeChapter = includeSubresources.Contains(HistorySubresource.Chapter);

        return TypedResults.Ok(_historyService.GetByChapter(chapterId, eventType)
            .Select(h =>
            {
                h.Series = series;
                h.Chapter = chapter;

                return MapToResource(h, includeSeries, includeChapter);
            }).ToList());
    }

    [HttpPost("failed/{id:int}")]
    public NoContent MarkAsFailed([FromRoute] int id)
    {
        _failedDownloadService.MarkAsFailed(id);
        return TypedResults.NoContent();
    }
}
