using NzbDrone.Core.Comic;

namespace Ocularr.Api.V1.Series;

public class SeriesPublisherResource
{
    public string? Name { get; set; }
    public PublisherType Type { get; set; }
}

public static class SeriesPublisherResourceMapper
{
    public static SeriesPublisherResource ToResource(this SeriesPublisher model)
    {
        return new SeriesPublisherResource
        {
            Name = model.Name,
            Type = model.Type
        };
    }

    public static SeriesPublisher ToModel(this SeriesPublisherResource resource)
    {
        return new SeriesPublisher
        {
            Name = resource.Name,
            Type = resource.Type
        };
    }
}
