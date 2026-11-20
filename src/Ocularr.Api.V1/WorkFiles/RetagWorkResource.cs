using Ocularr.Http.REST;

namespace Ocularr.Api.V1.WorkFiles;

public class TagDifferenceResource
{
    public string Field { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
}

public class RetagWorkResource : RestResource
{
    public int SeriesId { get; set; }
    public int? VolumeNumber { get; set; }
    public List<decimal> ChapterNumbers { get; set; } = [];
    public int WorkFileId { get; set; }
    public string Path { get; set; } = string.Empty;
    public List<TagDifferenceResource> Changes { get; set; } = [];
}

public static class RetagWorkResourceMapper
{
    public static RetagWorkResource ToResource(this NzbDrone.Core.MediaFiles.RetagWorkFilePreview model)
    {
        return new RetagWorkResource
        {
            Id = model.WorkFileId,
            SeriesId = model.SeriesId,
            VolumeNumber = model.VolumeNumber,
            ChapterNumbers = model.ChapterNumbers?.ToList() ?? new List<decimal>(),
            WorkFileId = model.WorkFileId,
            Path = model.Path ?? string.Empty,
            Changes = model.Changes?.Select(x => new TagDifferenceResource
            {
                Field = x.Key,
                OldValue = x.Value.Item1,
                NewValue = x.Value.Item2
            }).ToList() ?? []
        };
    }

    public static List<RetagWorkResource> ToResource(this IEnumerable<NzbDrone.Core.MediaFiles.RetagWorkFilePreview> models)
    {
        return models.Select(ToResource).ToList();
    }
}
