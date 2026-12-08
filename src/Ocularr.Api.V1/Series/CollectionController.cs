using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Works;
using Ocularr.Http;

namespace Ocularr.Api.V1.Series;

[V1ApiController]
public class CollectionController : Controller
{
    private readonly IEditionMonitoredService _editionMonitoredService;

    public CollectionController(IEditionMonitoredService editionMonitoredService)
    {
        _editionMonitoredService = editionMonitoredService;
    }

    [HttpPut("monitor")]
    [Consumes("application/json")]
    public NoContent SetCollectionsMonitored([FromBody] CollectionsMonitoredResource resource)
    {
        _editionMonitoredService.SetEditionsMonitored(resource.SeriesId, resource.CollectionIds, resource.Monitored);

        return TypedResults.NoContent();
    }
}
