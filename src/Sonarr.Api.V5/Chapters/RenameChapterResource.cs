using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Chapters;

public class RenameChapterResource : RestResource
{
    public int SeriesId { get; set; }
    public int VolumeNumber { get; set; }
    public List<int> ChapterNumbers { get; set; } = [];
    public int ChapterFileId { get; set; }
    public string? ExistingPath { get; set; }
    public string? NewPath { get; set; }
}

public static class RenameChapterResourceMapper
{
    public static RenameChapterResource ToResource(this NzbDrone.Core.MediaFiles.RenameChapterFilePreview model)
    {
        return new RenameChapterResource
        {
            Id = model.ChapterFileId,
            SeriesId = model.SeriesId,
            VolumeNumber = model.VolumeNumber,
            ChapterNumbers = model.ChapterNumbers.ToList(),
            ChapterFileId = model.ChapterFileId,
            ExistingPath = model.ExistingPath,
            NewPath = model.NewPath
        };
    }

    public static List<RenameChapterResource> ToResource(this IEnumerable<NzbDrone.Core.MediaFiles.RenameChapterFilePreview> models)
    {
        return models.Select(ToResource).ToList();
    }
}
