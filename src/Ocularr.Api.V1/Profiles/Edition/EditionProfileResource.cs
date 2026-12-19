using NzbDrone.Core.Profiles.Editions;
using Ocularr.Http.REST;

namespace Ocularr.Api.V1.Profiles.Edition;

public class EditionProfileResource : RestResource
{
    public string? Name { get; set; }
    public List<EditionProfileItemResource> Items { get; set; } = [];
}

public class EditionProfileItemResource
{
    public EditionProfileItemType Type { get; set; }
    public bool Allowed { get; set; }
    public EditionProfileMonitor Monitor { get; set; }
    public List<string> Values { get; set; } = [];
}

public static class EditionProfileResourceMapper
{
    public static EditionProfileResource ToResource(this EditionProfile model)
    {
        return new EditionProfileResource
        {
            Id = model.Id,
            Name = model.Name,
            Items = model.Items.ConvertAll(ToResource)
        };
    }

    public static EditionProfileItemResource ToResource(this EditionProfileItem model)
    {
        return new EditionProfileItemResource
        {
            Type = model.Type,
            Allowed = model.Allowed,
            Monitor = model.Monitor,
            Values = model.Values.ToList()
        };
    }

    public static EditionProfile ToModel(this EditionProfileResource resource)
    {
        return new EditionProfile
        {
            Id = resource.Id,
            Name = resource.Name,
            Items = resource.Items.ConvertAll(ToModel)
        };
    }

    public static EditionProfileItem ToModel(this EditionProfileItemResource resource)
    {
        return new EditionProfileItem
        {
            Type = resource.Type,
            Allowed = resource.Allowed,
            Monitor = resource.Monitor,
            Values = resource.Values.ToList()
        };
    }

    public static List<EditionProfileResource> ToResource(this IEnumerable<EditionProfile> models)
    {
        return models.Select(m => m.ToResource()).ToList();
    }
}
