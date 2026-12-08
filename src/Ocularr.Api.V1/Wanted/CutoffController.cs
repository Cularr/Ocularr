using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Works;
using NzbDrone.SignalR;
using Ocularr.Api.V1.Works;
using Ocularr.Http;
using Ocularr.Http.Extensions;

namespace Ocularr.Api.V1.Wanted;

[V1ApiController("wanted/cutoff")]
public class CutoffController : WorkControllerWithSignalR
{
    private readonly IWorkCutoffService _workCutoffService;

    public CutoffController(IWorkCutoffService workCutoffService,
                        IWorkService workService,
                        ISeriesService seriesService,
                        IUpgradableSpecification upgradableSpecification,
                        ICustomFormatCalculationService formatCalculator,
                        IMediaFileService mediaFileService,
                        IMapWorkCoversToLocal workCoverMapper,
                        IBroadcastSignalRMessage signalRBroadcaster)
        : base(workService, seriesService, upgradableSpecification, formatCalculator, mediaFileService, workCoverMapper, signalRBroadcaster)
    {
        _workCutoffService = workCutoffService;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<PagingResource<WorkResource>> GetCutoffUnmetWorks(
        [FromQuery] PagingRequestResource paging,
        [FromQuery] bool monitored = true,
        [FromQuery] List<int>? seriesIds = null,
        [FromQuery] List<int>? qualityProfileIds = null,
        [FromQuery] List<SeriesType>? seriesType = null,
        [FromQuery] List<Order>? ordering = null,
        [FromQuery] List<WorkKind>? kind = null,
        [FromQuery] HashSet<int>? seriesTags = null,
        [FromQuery] List<int>? quality = null,
        [FromQuery] CutoffSubresource[]? includeSubresources = null)
    {
        var pagingResource = new PagingResource<WorkResource>(paging);
        var pagingSpec = pagingResource.MapToPagingSpec<WorkResource, Work>(
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "works.releaseDateUtc",
                "works.lastSearchTime",
                "series.sortTitle",
                "quality"
            },
            "works.releaseDateUtc",
            SortDirection.Ascending);

        if (monitored)
        {
            pagingSpec.FilterExpressions.Add(v => v.Monitored == true && v.InMonitoredEdition == true);
        }
        else
        {
            pagingSpec.FilterExpressions.Add(v => v.Monitored == false || v.InMonitoredEdition == false);
        }

        if (seriesIds?.Any() == true)
        {
            pagingSpec.FilterExpressions.Add(e => seriesIds.Contains(e.SeriesId));
        }

        if (qualityProfileIds?.Any() == true)
        {
            pagingSpec.FilterExpressions.Add(e => qualityProfileIds.Contains(e.Series.QualityProfileId));
        }

        if (seriesType?.Any() == true)
        {
            pagingSpec.FilterExpressions.Add(e => seriesType.Contains(e.Series.SeriesType));
        }

        if (ordering?.Any() == true)
        {
            pagingSpec.FilterExpressions.Add(e => ordering.Contains(e.Series.Ordering));
        }

        if (kind?.Any() == true)
        {
            pagingSpec.FilterExpressions.Add(e => kind.Contains(e.Kind));
        }

        var includeSeries = includeSubresources.Contains(CutoffSubresource.Series);
        var includeWorkFile = includeSubresources.Contains(CutoffSubresource.WorkFile);
        var includeImages = includeSubresources.Contains(CutoffSubresource.Images);

        var resource = pagingSpec.ApplyToPage(spec => _workCutoffService.WorksWhereCutoffUnmet(spec, seriesTags, quality), v => MapToResource(v, includeSeries, includeWorkFile, includeImages));

        return TypedResults.Ok(resource);
    }
}
