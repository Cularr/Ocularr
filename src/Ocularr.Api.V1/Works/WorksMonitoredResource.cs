namespace Ocularr.Api.V1.Works;

public class WorksMonitoredResource
{
    public required List<int> WorkIds { get; set; }
    public bool Monitored { get; set; }
    public bool IncludeBoundWorks { get; set; } = true;
    public int? SeriesId { get; set; }
}
