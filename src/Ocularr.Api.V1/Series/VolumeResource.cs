using NzbDrone.Core.MediaCover;
using NzbDrone.Core.Works;

namespace Ocularr.Api.V1.Series;

public class VolumeResource
{
    public int WorkId { get; set; }
    public int VolumeNumber { get; set; }
    public string? NumberLabel { get; set; }
    public bool Monitored { get; set; }
    public string? Title { get; set; }
    public VolumeStatisticsResource? Statistics { get; set; }
    public List<MediaCover>? Images { get; set; }
}

public static class VolumeResourceMapper
{
    public static VolumeResource ToResource(this Work model, bool includeImages = false)
    {
        return new VolumeResource
        {
            WorkId = model.Id,
            VolumeNumber = (int)(model.EffectiveNumber ?? 0),
            NumberLabel = model.NumberLabel,
            Monitored = model.Monitored,
            Title = model.Title,
            Images = includeImages ? model.Images : null
        };
    }

    public static List<VolumeResource> ToResource(this IEnumerable<Work> models, bool includeImages = false)
    {
        return models.Select(s => ToResource(s, includeImages)).ToList();
    }

    public static List<VolumeResource> ToEditionVolumeResource(this IEnumerable<Work> models, bool includeImages = false)
    {
        return models.Where(w => w.Kind == WorkKind.Volume && w.InEdition).ToResource(includeImages);
    }
}
