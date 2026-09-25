using NzbDrone.Common.Extensions;
using NzbDrone.Core.DataAugmentation.Scene;

namespace Sonarr.Api.V5.Series;

public class AlternateTitleResource
{
    public string? Title { get; set; }
    public int? VolumeNumber { get; set; }
    public int? SceneVolumeNumber { get; set; }
    public string? SceneOrigin { get; set; }
    public string? Comment { get; set; }
}

public static class AlternateTitleResourceMapper
{
    public static AlternateTitleResource ToResource(this SceneMapping sceneMapping)
    {
        var comment = sceneMapping.Comment;

        if (comment.IsNullOrWhiteSpace() && sceneMapping.FilterRegex.IsNotNullOrWhiteSpace())
        {
            comment = "Limited matching";
        }

        return new AlternateTitleResource
        {
            Title = sceneMapping.Title,
            VolumeNumber = sceneMapping.VolumeNumber,
            SceneVolumeNumber = sceneMapping.SceneVolumeNumber,
            SceneOrigin = sceneMapping.SceneOrigin,
            Comment = comment
        };
    }
}
