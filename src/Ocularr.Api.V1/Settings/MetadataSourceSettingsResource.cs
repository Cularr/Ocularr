using NzbDrone.Core.Configuration;
using Ocularr.Http.REST;

namespace Ocularr.Api.V1.Settings;

public class MetadataSourceSettingsResource : RestResource
{
    public int PreferredMetadataLanguage { get; set; }
    public WriteComicTagsType WriteComicTags { get; set; }
    public WriteComicTagsFormat WriteComicTagsFormat { get; set; }
    public bool ScrubComicTags { get; set; }
    public ContentRatingLevel MaxContentRating { get; set; }
}

public static class MetadataSourceSettingsResourceMapper
{
    public static MetadataSourceSettingsResource ToResource(IConfigService model)
    {
        return new MetadataSourceSettingsResource
        {
            PreferredMetadataLanguage = model.PreferredMetadataLanguage,
            WriteComicTags = model.WriteComicTags,
            WriteComicTagsFormat = model.WriteComicTagsFormat,
            ScrubComicTags = model.ScrubComicTags,
            MaxContentRating = model.MaxContentRating
        };
    }
}
