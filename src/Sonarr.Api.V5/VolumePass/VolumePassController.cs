using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Comic;
using Sonarr.Http;

namespace Sonarr.Api.V5.VolumePass;

[V5ApiController]
public class VolumePassController : Controller
{
    private readonly ISeriesService _seriesService;
    private readonly IChapterMonitoredService _chapterMonitoredService;

    public VolumePassController(ISeriesService seriesService, IChapterMonitoredService chapterMonitoredService)
    {
        _seriesService = seriesService;
        _chapterMonitoredService = chapterMonitoredService;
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
                foreach (var seriesVolume in series.Volumes)
                {
                    var volume = s.Volumes.FirstOrDefault(c => c.VolumeNumber == seriesVolume.VolumeNumber);

                    if (volume != null)
                    {
                        seriesVolume.Monitored = volume.Monitored;
                    }
                }
            }

            if (resource.MonitoringOptions != null && resource.MonitoringOptions.Monitor == MonitorTypes.None)
            {
                series.Monitored = false;
            }

            _chapterMonitoredService.SetChapterMonitoredStatus(series, resource.MonitoringOptions.ToModel());
        }

        return TypedResults.NoContent();
    }
}
