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
using NzbDrone.Core.Works;
using Ocularr.Api.V1.Series;
using Ocularr.Api.V1.Works;
using Ocularr.Http;
using Ocularr.Http.Extensions;

namespace Ocularr.Api.V1.History;

[V1ApiController]
public class HistoryController : Controller
{
    private readonly IHistoryService _historyService;
    private readonly ICustomFormatCalculationService _formatCalculator;
    private readonly IUpgradableSpecification _upgradableSpecification;
    private readonly IFailedDownloadService _failedDownloadService;
    private readonly ISeriesService _seriesService;
    private readonly IWorkService _workService;

    public HistoryController(IHistoryService historyService,
                         ICustomFormatCalculationService formatCalculator,
                         IUpgradableSpecification upgradableSpecification,
                         IFailedDownloadService failedDownloadService,
                         ISeriesService seriesService,
                         IWorkService workService)
    {
        _historyService = historyService;
        _formatCalculator = formatCalculator;
        _upgradableSpecification = upgradableSpecification;
        _failedDownloadService = failedDownloadService;
        _seriesService = seriesService;
        _workService = workService;
    }

    protected HistoryResource MapToResource(WorkHistory model, bool includeSeries, bool includeWork)
    {
        var resource = model.ToResource(_formatCalculator);

        if (includeSeries)
        {
            resource.Series = model.Series.ToResource();
        }

        if (includeWork)
        {
            resource.Work = model.Work.ToResource();
        }

        if (model.Series != null)
        {
            resource.QualityCutoffNotMet = _upgradableSpecification.QualityCutoffNotMet(model.Series.QualityProfile.Value, model.Quality);
        }

        return resource;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<PagingResource<HistoryResource>> GetHistory([FromQuery] PagingRequestResource paging, [FromQuery(Name = "eventType")] int[]? eventTypes, int? workId, string? downloadId, [FromQuery] int[]? seriesIds = null, [FromQuery] int[]? languages = null, [FromQuery] int[]? quality = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var pagingResource = new PagingResource<HistoryResource>(paging);
        var pagingSpec = pagingResource.MapToPagingSpec<HistoryResource, WorkHistory>(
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

        if (workId.HasValue)
        {
            pagingSpec.FilterExpressions.Add(h => h.WorkId == workId);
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
        var includeWork = includeSubresources.Contains(HistorySubresource.Work);

        return TypedResults.Ok(pagingSpec.ApplyToPage(h => _historyService.Paged(pagingSpec, languages, quality), h => MapToResource(h, includeSeries, includeWork)));
    }

    [HttpGet("since")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetHistorySince(DateTime date, WorkHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var includeSeries = includeSubresources.Contains(HistorySubresource.Series);
        var includeWork = includeSubresources.Contains(HistorySubresource.Work);

        return TypedResults.Ok(_historyService.Since(date, eventType).Select(h => MapToResource(h, includeSeries, includeWork)).ToList());
    }

    [HttpGet("series")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetSeriesHistory(int seriesId, WorkHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var series = _seriesService.GetSeries(seriesId);
        var includeSeries = includeSubresources.Contains(HistorySubresource.Series);
        var includeWork = includeSubresources.Contains(HistorySubresource.Work);

        return TypedResults.Ok(_historyService.GetBySeries(seriesId, eventType).Select(h =>
        {
            h.Series = series;

            return MapToResource(h, includeSeries, includeWork);
        }).ToList());
    }

    [HttpGet("volume")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetVolumeHistory(int seriesId, int? volumeWorkId = null, int? volumeNumber = null, WorkHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var series = _seriesService.GetSeries(seriesId);
        var includeSeries = includeSubresources.Contains(HistorySubresource.Series);
        var includeWork = includeSubresources.Contains(HistorySubresource.Work);

        var history = volumeNumber.HasValue && !volumeWorkId.HasValue
            ? _historyService.GetByYear(seriesId, volumeNumber.Value, eventType)
            : _historyService.GetByVolume(seriesId, volumeWorkId ?? 0, eventType);

        return TypedResults.Ok(history.Select(h =>
        {
            h.Series = series;

            return MapToResource(h, includeSeries, includeWork);
        }).ToList());
    }

    [HttpGet("work")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetWorkHistory(int workId, WorkHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var chapter = _workService.GetWork(workId);
        var series = _seriesService.GetSeries(chapter.SeriesId);
        var includeSeries = includeSubresources.Contains(HistorySubresource.Series);
        var includeWork = includeSubresources.Contains(HistorySubresource.Work);

        return TypedResults.Ok(_historyService.GetByWork(workId, eventType)
            .Select(h =>
            {
                h.Series = series;
                h.Work = chapter;

                return MapToResource(h, includeSeries, includeWork);
            }).ToList());
    }

    [HttpPost("failed/{id:int}")]
    public NoContent MarkAsFailed([FromRoute] int id)
    {
        _failedDownloadService.MarkAsFailed(id);
        return TypedResults.NoContent();
    }
}
