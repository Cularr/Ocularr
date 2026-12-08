namespace Ocularr.Api.V1.Series;

public class CollectionsMonitoredResource
{
    public int SeriesId { get; set; }
    public required List<int> CollectionIds { get; set; }
    public bool Monitored { get; set; }
}
