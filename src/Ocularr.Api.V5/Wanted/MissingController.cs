using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Works;
using NzbDrone.SignalR;
using Ocularr.Api.V5.Works;
using Ocularr.Http;
using Ocularr.Http.Extensions;

namespace Ocularr.Api.V5.Wanted;

[V5ApiController("wanted/missing")]
public class MissingController : WorkControllerWithSignalR
{
    public MissingController(IWorkService workService,
                         ISeriesService seriesService,
                         IUpgradableSpecification upgradableSpecification,
                         ICustomFormatCalculationService formatCalculator,
                         IMediaFileService mediaFileService,
                         IBroadcastSignalRMessage signalRBroadcaster)
        : base(workService, seriesService, upgradableSpecification, formatCalculator, mediaFileService, signalRBroadcaster)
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
            pagingSpec.FilterExpressions.Add(v => v.Monitored == true && v.Series.Monitored == true);
        }
        else
        {
            pagingSpec.FilterExpressions.Add(v => v.Monitored == false || v.Series.Monitored == false);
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

        var includeSeries = includeSubresources.Contains(MissingSubresource.Series);
        var includeImages = includeSubresources.Contains(MissingSubresource.Images);

        var resource = pagingSpec.ApplyToPage(spec => _workService.WorksWithoutFiles(spec, seriesTags), v => MapToResource(v, includeSeries, false, includeImages));

        return TypedResults.Ok(resource);
    }
}
