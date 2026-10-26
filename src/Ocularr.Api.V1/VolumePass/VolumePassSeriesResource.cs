using Ocularr.Api.V1.Series;

namespace Ocularr.Api.V1.VolumePass;

public class VolumePassSeriesResource
{
    public int Id { get; set; }
    public bool? Monitored { get; set; }
    public List<VolumeResource> Volumes { get; set; } = [];
}
