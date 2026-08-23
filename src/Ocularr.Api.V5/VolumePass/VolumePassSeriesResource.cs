using Ocularr.Api.V5.Series;

namespace Ocularr.Api.V5.VolumePass;

public class VolumePassSeriesResource
{
    public int Id { get; set; }
    public bool? Monitored { get; set; }
    public List<VolumeResource> Volumes { get; set; } = [];
}
