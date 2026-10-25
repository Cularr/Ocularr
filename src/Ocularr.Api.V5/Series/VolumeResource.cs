using System.Text.Json.Serialization;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.Works;

namespace Ocularr.Api.V5.Series;

public class VolumeResource
{
    public int WorkId { get; set; }
    public int VolumeNumber { get; set; }
    public bool Monitored { get; set; }
    public string? Title { get; set; }
    public VolumeStatisticsResource? Statistics { get; set; }
    public List<MediaCover>? Images { get; set; }

    [JsonIgnore]
    public int? StatisticsVolumeNumber { get; set; }
}

public static class VolumeResourceMapper
{
    public static VolumeResource ToResource(this Work model, bool includeImages = false)
    {
        return new VolumeResource
        {
            WorkId = model.Id,
            VolumeNumber = (int)(model.EffectiveNumber ?? 0),
            StatisticsVolumeNumber = (int?)model.EffectiveNumber,
            Monitored = model.Monitored,
            Title = model.Title,
            Images = includeImages ? model.Images : null
        };
    }

    public static List<VolumeResource> ToResource(this IEnumerable<Work> models, bool includeImages = false)
    {
        return models.Select(s => ToResource(s, includeImages)).ToList();
    }
}
