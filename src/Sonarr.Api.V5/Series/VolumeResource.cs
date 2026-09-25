using NzbDrone.Core.MediaCover;
using NzbDrone.Core.Comic;

namespace Sonarr.Api.V5.Series;

public class VolumeResource
{
    public int VolumeNumber { get; set; }
    public bool Monitored { get; set; }
    public VolumeStatisticsResource? Statistics { get; set; }
    public List<MediaCover>? Images { get; set; }
}

public static class VolumeResourceMapper
{
    public static VolumeResource ToResource(this Volume model, bool includeImages = false)
    {
        return new VolumeResource
        {
            VolumeNumber = model.VolumeNumber,
            Monitored = model.Monitored,
            Images = includeImages ? model.Images : null
        };
    }

    public static Volume ToModel(this VolumeResource resource)
    {
        return new Volume
        {
            VolumeNumber = resource.VolumeNumber,
            Monitored = resource.Monitored
        };
    }

    public static List<VolumeResource> ToResource(this IEnumerable<Volume> models, bool includeImages = false)
    {
        return models.Select(s => ToResource(s, includeImages)).ToList();
    }

    public static List<Volume> ToModel(this IEnumerable<VolumeResource> resources)
    {
        return resources.Select(ToModel).ToList();
    }
}
