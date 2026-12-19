using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Works;
using Ocularr.Http;

namespace Ocularr.Api.V1.VolumePass;

[V1ApiController]
public class VolumePassController : Controller
{
    private readonly ISeriesService _seriesService;
    private readonly IWorkMonitoredService _workMonitoredService;
    private readonly IWorkService _workService;
    private readonly IEditionMonitoredService _editionMonitoredService;
    private readonly IApplyEditionProfileService _applyEditionProfileService;

    public VolumePassController(ISeriesService seriesService, IWorkMonitoredService workMonitoredService, IWorkService workService, IEditionMonitoredService editionMonitoredService, IApplyEditionProfileService applyEditionProfileService)
    {
        _seriesService = seriesService;
        _workMonitoredService = workMonitoredService;
        _workService = workService;
        _editionMonitoredService = editionMonitoredService;
        _applyEditionProfileService = applyEditionProfileService;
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
                _editionMonitoredService.SetSelectedEditionMonitored(series, s.Monitored.Value);
            }

            if (s.Volumes.Any())
            {
                foreach (var volumeWork in _workService.GetWorksBySeries(series.Id).Where(w => w.Kind == WorkKind.Volume))
                {
                    var volume = s.Volumes.FirstOrDefault(c => c.WorkId == volumeWork.Id);

                    if (volume != null)
                    {
                        _workService.SetWorkMonitored(volumeWork.Id, volume.Monitored, series.Id);
                    }
                }
            }

            if (resource.MonitoringOptions != null && resource.MonitoringOptions.Monitor == MonitorTypes.None)
            {
                _editionMonitoredService.SetSelectedEditionMonitored(series, false);
            }

            if (resource.MonitoringOptions?.Monitor == MonitorTypes.UnmonitorHiddenEditions)
            {
                if (_editionMonitoredService.UnmonitorHiddenEditions(series))
                {
                    _applyEditionProfileService.SwitchToManualIfEditionsDiffer(series);
                }
            }
            else
            {
                _workMonitoredService.SetWorkMonitoredStatus(series, resource.MonitoringOptions.ToModel());
            }
        }

        return TypedResults.NoContent();
    }
}
