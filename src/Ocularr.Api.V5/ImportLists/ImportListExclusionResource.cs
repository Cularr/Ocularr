using NzbDrone.Core.ImportLists.Exclusions;
using Ocularr.Http.REST;

namespace Ocularr.Api.V5.ImportLists;

public class ImportListExclusionResource : RestResource
{
    public Guid ForeignSeriesId { get; set; }
    public string? Title { get; set; }
}

public static class ImportListExclusionResourceMapper
{
    public static ImportListExclusionResource ToResource(this ImportListExclusion model)
    {
        return new ImportListExclusionResource
        {
            Id = model.Id,
            ForeignSeriesId = model.ForeignSeriesId,
            Title = model.Title,
        };
    }

    public static ImportListExclusion ToModel(this ImportListExclusionResource resource)
    {
        return new ImportListExclusion
        {
            Id = resource.Id,
            ForeignSeriesId = resource.ForeignSeriesId,
            Title = resource.Title
        };
    }

    public static List<ImportListExclusionResource> ToResource(this IEnumerable<ImportListExclusion> models)
    {
        return models.Select(ToResource).ToList();
    }
}
