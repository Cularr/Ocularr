namespace Ocularr.Api.V5.Works;

public class WorksMonitoredResource
{
    public required List<int> WorkIds { get; set; }
    public bool Monitored { get; set; }
}
