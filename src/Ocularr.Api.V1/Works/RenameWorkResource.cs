using Ocularr.Http.REST;

namespace Ocularr.Api.V1.Works;

public class RenameWorkResource : RestResource
{
    public int SeriesId { get; set; }
    public int? VolumeNumber { get; set; }
    public List<decimal> WorkNumbers { get; set; } = [];
    public int WorkFileId { get; set; }
    public string? ExistingPath { get; set; }
    public string? NewPath { get; set; }
}

public static class RenameWorkResourceMapper
{
    public static RenameWorkResource ToResource(this NzbDrone.Core.MediaFiles.RenameWorkFilePreview model)
    {
        return new RenameWorkResource
        {
            Id = model.WorkFileId,
            SeriesId = model.SeriesId,
            VolumeNumber = model.VolumeNumber,
            WorkNumbers = model.ChapterNumbers.ToList(),
            WorkFileId = model.WorkFileId,
            ExistingPath = model.ExistingPath,
            NewPath = model.NewPath
        };
    }

    public static List<RenameWorkResource> ToResource(this IEnumerable<NzbDrone.Core.MediaFiles.RenameWorkFilePreview> models)
    {
        return models.Select(ToResource).ToList();
    }
}
