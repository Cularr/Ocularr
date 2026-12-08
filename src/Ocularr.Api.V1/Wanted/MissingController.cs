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

[V1ApiController("wanted/missing")]
public class MissingController : WorkControllerWithSignalR
{
    public MissingController(IWorkService workService,
                         ISeriesService seriesService,
                         IUpgradableSpecification upgradableSpecification,
                         ICustomFormatCalculationService formatCalculator,
                         IMediaFileService mediaFileService,
                         IMapWorkCoversToLocal workCoverMapper,
                         IBroadcastSignalRMessage signalRBroadcaster)
        : base(workService, seriesService, upgradableSpecification, formatCalculator, mediaFileService, workCoverMapper, signalRBroadcaster)
    {
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<PagingResource<WorkResource>> GetMissingWorks(
        [FromQuery] PagingRequestResource paging,
        [FromQuery] bool monitored = true,
        [FromQuery] bool includeSpecials = true,
        [FromQuery] List<int>? seriesIds = null,
        [FromQuery] List<int>? qualityProfileIds = null,
        [FromQuery] List<SeriesType>? seriesType = null,
        [FromQuery] List<Order>? ordering = null,
        [FromQuery] List<WorkKind>? kind = null,
        [FromQuery] HashSet<int>? seriesTags = null,
        [FromQuery] MissingSubresource[]? includeSubresources = null)
    {
        var pagingResource = new PagingResource<WorkResource>(paging);
        var pagingSpec = pagingResource.MapToPagingSpec<WorkResource, Work>(
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "works.releaseDateUtc",
                "works.lastSearchTime",
                "series.sortTitle"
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

        var includeSeries = includeSubresources.Contains(MissingSubresource.Series);
        var includeImages = includeSubresources.Contains(MissingSubresource.Images);

        var resource = pagingSpec.ApplyToPage(spec => _workService.WorksWithoutFiles(spec, includeSpecials, seriesTags), v => MapToResource(v, includeSeries, false, includeImages));

        return TypedResults.Ok(resource);
    }
}
