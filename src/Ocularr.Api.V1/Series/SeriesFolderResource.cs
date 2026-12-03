using NzbDrone.Core.Languages;

namespace Ocularr.Api.V1.Series;

public class SeriesFolderResource
{
    public required Language Language { get; set; }
    public required string Folder { get; set; }
    public List<string> FolderOptions { get; set; } = [];
}
