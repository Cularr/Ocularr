using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Works;
using NzbDrone.SignalR;
using Ocularr.Http;
using Ocularr.Http.REST;
using Ocularr.Http.REST.Attributes;

namespace Ocularr.Api.V1.Works;

[V1ApiController]
public class WorkController : WorkControllerWithSignalR
{
    public WorkController(ISeriesService seriesService,
                         IWorkService workService,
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
    public Results<Ok<List<WorkResource>>, BadRequest> GetWorks(int? seriesId, int? volumeNumber, [FromQuery]List<int> workIds, int? workFileId, [FromQuery] WorkSubresource[]? includeSubresources = null)
    {
        var includeSeries = includeSubresources.Contains(WorkSubresource.Series);
        var includeWorkFile = includeSubresources.Contains(WorkSubresource.WorkFile);
        var includeImages = includeSubresources.Contains(WorkSubresource.Images);

        if (seriesId.HasValue)
        {
            if (volumeNumber.HasValue)
            {
                return TypedResults.Ok(MapToResource(_workService.GetWorksByVolume(seriesId.Value, volumeNumber.Value), includeSeries, includeWorkFile, includeImages));
            }

            return TypedResults.Ok(MapToResource(_workService.GetWorksBySeries(seriesId.Value), includeSeries, includeWorkFile, includeImages));
        }
        else if (workIds.Any())
        {
            return TypedResults.Ok(MapToResource(_workService.GetWorks(workIds), includeSeries, includeWorkFile, includeImages));
        }
        else if (workFileId.HasValue)
        {
            return TypedResults.Ok(MapToResource(_workService.GetWorksByFileId(workFileId.Value), includeSeries, includeWorkFile, includeImages));
        }

        throw new BadRequestException("seriesId, workIds or workFileId must be provided");
    }

    [RestPutById]
    [Consumes("application/json")]
    public Ok<WorkResource> SetWorkMonitored([FromRoute] int id, [FromBody] WorkResource resource)
    {
        var seriesId = resource.SeriesId > 0 ? resource.SeriesId : (int?)null;

        _workService.SetWorkMonitored(id, resource.Monitored, seriesId);

        resource = MapToResource(GetMonitoredWorks(new List<int> { id }, seriesId), false, false, false).Single();

        return TypedResults.Ok(resource);
    }

    [HttpPut("monitor")]
    [Consumes("application/json")]
    public Ok<List<WorkResource>> SetWorksMonitored([FromBody] WorksMonitoredResource resource, [FromQuery] WorkSubresource[]? includeSubresources = null)
    {
        var includeImages = includeSubresources.Contains(WorkSubresource.Images);

        if (resource.WorkIds.Count == 1 && resource.IncludeBoundWorks)
        {
            _workService.SetWorkMonitored(resource.WorkIds.First(), resource.Monitored, resource.SeriesId);
        }
        else
        {
            _workService.SetWorkMonitored(resource.WorkIds, resource.Monitored, resource.IncludeBoundWorks, resource.SeriesId);
        }

        var resources = MapToResource(GetMonitoredWorks(resource.WorkIds, resource.SeriesId), false, false, includeImages);

        return TypedResults.Ok(resources);
    }

    private List<Work> GetMonitoredWorks(List<int> workIds, int? seriesId)
    {
        if (!seriesId.HasValue)
        {
            return _workService.GetWorks(workIds);
        }

        return _workService.GetWorksBySeries(seriesId.Value).Where(w => workIds.Contains(w.Id)).ToList();
    }
}
