using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Works;
using Ocularr.Http;

namespace Ocularr.Api.V5.VolumePass;

[V5ApiController]
public class VolumePassController : Controller
{
    private readonly ISeriesService _seriesService;
    private readonly IWorkMonitoredService _workMonitoredService;
    private readonly IWorkService _workService;

    public VolumePassController(ISeriesService seriesService, IWorkMonitoredService workMonitoredService, IWorkService workService)
    {
        _seriesService = seriesService;
        _workMonitoredService = workMonitoredService;
        _workService = workService;
    }

    [HttpPost]
    [Consumes("application/json")]
    public NoContent UpdateAll([FromBody] VolumePassResource resource)
    {
        var seriesToUpdate = _seriesService.GetSeries(resource.Series.Select(s => s.Id));

        foreach (var s in resource.Series)
        {
            var series = seriesToUpdate.Single(c => c.Id == s.Id);

            if (s.Monitored.HasValue)
            {
                series.Monitored = s.Monitored.Value;
            }

            if (s.Volumes.Any())
            {
                foreach (var volumeWork in _workService.GetWorksBySeries(series.Id).Where(w => w.Kind == WorkKind.Volume))
                {
                    var volume = s.Volumes.FirstOrDefault(c => c.WorkId > 0 ? c.WorkId == volumeWork.Id : volumeWork.MatchesNumber(c.VolumeNumber));

                    if (volume != null)
                    {
                        _workService.SetWorkMonitored(volumeWork.Id, volume.Monitored);
                    }
                }
            }

            if (resource.MonitoringOptions != null && resource.MonitoringOptions.Monitor == MonitorTypes.None)
            {
                series.Monitored = false;
            }

            _workMonitoredService.SetWorkMonitoredStatus(series, resource.MonitoringOptions.ToModel());
        }

        return TypedResults.NoContent();
    }
}
