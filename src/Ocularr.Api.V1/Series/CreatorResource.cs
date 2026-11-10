using NzbDrone.Core.Comic;

namespace Ocularr.Api.V1.Series;

public class CreatorResource
{
    public string? Name { get; set; }
    public List<CreatorRole> Roles { get; set; } = [];
}
