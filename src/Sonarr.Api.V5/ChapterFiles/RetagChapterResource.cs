using Sonarr.Http.REST;

namespace Sonarr.Api.V5.ChapterFiles;

public class TagDifference
{
    public string Field { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
}

public class RetagChapterResource : RestResource
{
    public int SeriesId { get; set; }
    public int VolumeNumber { get; set; }
    public List<int> ChapterNumbers { get; set; } = new List<int>();
    public int ChapterFileId { get; set; }
    public string Path { get; set; } = string.Empty;
    public List<TagDifference> Changes { get; set; } = new List<TagDifference>();
}

public static class RetagChapterResourceMapper
{
    public static RetagChapterResource ToResource(this NzbDrone.Core.MediaFiles.RetagChapterFilePreview model) =>
        new RetagChapterResource
        {
            SeriesId = model.SeriesId,
            VolumeNumber = model.VolumeNumber,
            ChapterNumbers = model.ChapterNumbers?.ToList() ?? new List<int>(),
            ChapterFileId = model.ChapterFileId,
            Path = model.Path ?? string.Empty,
            Changes = model.Changes?.Select(x => new TagDifference
            {
                Field = x.Key,
                OldValue = x.Value.Item1,
                NewValue = x.Value.Item2
            }).ToList() ?? []
        };

    public static List<RetagChapterResource> ToResource(this IEnumerable<NzbDrone.Core.MediaFiles.RetagChapterFilePreview> models) =>
        [.. models.Select(ToResource)];
}
