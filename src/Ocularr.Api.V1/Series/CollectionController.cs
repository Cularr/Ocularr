using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Works;
using Ocularr.Http;

namespace Ocularr.Api.V1.Series;

[V1ApiController]
public class CollectionController : Controller
{
    private readonly ISeriesService _seriesService;
    private readonly IEditionMonitoredService _editionMonitoredService;
    private readonly IApplyEditionProfileService _applyEditionProfileService;

    public CollectionController(ISeriesService seriesService, IEditionMonitoredService editionMonitoredService, IApplyEditionProfileService applyEditionProfileService)
    {
        _seriesService = seriesService;
        _editionMonitoredService = editionMonitoredService;
        _applyEditionProfileService = applyEditionProfileService;
    }

    [HttpPut("monitor")]
    [Consumes("application/json")]
    public NoContent SetCollectionsMonitored([FromBody] CollectionsMonitoredResource resource)
    {
        _editionMonitoredService.SetEditionsMonitored(resource.SeriesId, resource.CollectionIds, resource.Monitored);

        var series = _seriesService.GetSeries(resource.SeriesId);

        if (resource.CollectionIds.Any(id => id != series.SelectedCollectionId))
        {
            _applyEditionProfileService.SwitchToManualIfEditionsDiffer(series);
        }

        return TypedResults.NoContent();
    }
}
