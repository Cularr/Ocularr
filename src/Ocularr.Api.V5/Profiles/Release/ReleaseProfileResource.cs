using NzbDrone.Core.Profiles.Releases;
using Ocularr.Http.REST;

namespace Ocularr.Api.V5.Profiles.Release;

public class ReleaseProfileResource : RestResource
{
    public string? Name { get; set; }
    public bool Enabled { get; set; }
    public List<string> Required { get; set; } = [];
    public List<string> Ignored { get; set; } = [];
    public bool ReleaseDateRestriction { get; set; }
    public int? ReleaseDateGracePeriod { get; set; }
    public bool AllowVolumePackWithoutAllChaptersReleased { get; set; }
    public List<int> IndexerIds { get; set; } = [];
    public HashSet<int> Tags { get; set; } = [];
    public HashSet<int> ExcludedTags { get; set; } = [];
}

public static class RestrictionResourceMapper
{
    public static ReleaseProfileResource ToResource(this ReleaseProfile model)
    {
        return new ReleaseProfileResource
        {
            Id = model.Id,
            Name = model.Name,
            Enabled = model.Enabled,
            Required = model.Required ?? [],
            Ignored = model.Ignored ?? [],
            ReleaseDateRestriction = model.ReleaseDateRestriction,
            ReleaseDateGracePeriod = model.ReleaseDateGracePeriod,
            AllowVolumePackWithoutAllChaptersReleased = model.AllowVolumePackWithoutAllChaptersReleased,
            IndexerIds = model.IndexerIds ?? [],
            Tags = model.Tags ?? [],
            ExcludedTags = model.ExcludedTags ?? [],
        };
    }

    public static ReleaseProfile ToModel(this ReleaseProfileResource resource)
    {
        return new ReleaseProfile
        {
            Id = resource.Id,
            Name = resource.Name,
            Enabled = resource.Enabled,
            Required = resource.Required,
            Ignored = resource.Ignored,
            ReleaseDateRestriction = resource.ReleaseDateRestriction,
            ReleaseDateGracePeriod = resource.ReleaseDateGracePeriod ?? 0,
            AllowVolumePackWithoutAllChaptersReleased = resource.AllowVolumePackWithoutAllChaptersReleased,
            IndexerIds = resource.IndexerIds,
            Tags = resource.Tags,
            ExcludedTags = resource.ExcludedTags
        };
    }

    public static List<ReleaseProfileResource> ToResource(this IEnumerable<ReleaseProfile> models)
    {
        return models.Select(ToResource).ToList();
    }
}
