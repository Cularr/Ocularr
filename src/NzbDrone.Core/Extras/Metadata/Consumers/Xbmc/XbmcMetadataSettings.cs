using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Extras.Metadata.Consumers.Xbmc
{
    public class XbmcSettingsValidator : AbstractValidator<XbmcMetadataSettings>
    {
    }

    public class XbmcMetadataSettings : IProviderConfig
    {
        private static readonly XbmcSettingsValidator Validator = new XbmcSettingsValidator();

        public XbmcMetadataSettings()
        {
            SeriesMetadata = true;
            SeriesMetadataChapterGuide = false;
            SeriesMetadataUrl = false;
            ChapterMetadata = true;
            SeriesImages = true;
            VolumeImages = true;
            ChapterImages = true;
        }

        [FieldDefinition(0, Label = "MetadataSettingsSeriesMetadata", Type = FieldType.Checkbox, Section = MetadataSectionType.Metadata, HelpText = "MetadataXmbcSettingsSeriesMetadataHelpText")]
        public bool SeriesMetadata { get; set; }

        [FieldDefinition(1, Label = "MetadataSettingsSeriesMetadataChapterGuide", Type = FieldType.Checkbox, Section = MetadataSectionType.Metadata, HelpText = "MetadataXmbcSettingsSeriesMetadataChapterGuideHelpText", Advanced = true)]
        public bool SeriesMetadataChapterGuide { get; set; }

        [FieldDefinition(2, Label = "MetadataSettingsSeriesMetadataUrl", Type = FieldType.Checkbox, Section = MetadataSectionType.Metadata, HelpText = "MetadataXmbcSettingsSeriesMetadataUrlHelpText", Advanced = true)]
        public bool SeriesMetadataUrl { get; set; }

        [FieldDefinition(3, Label = "MetadataSettingsChapterMetadata", Type = FieldType.Checkbox, Section = MetadataSectionType.Metadata, HelpText = "<filename>.nfo")]
        public bool ChapterMetadata { get; set; }

        [FieldDefinition(4, Label = "MetadataSettingsChapterMetadataImageThumbs", Type = FieldType.Checkbox, Section = MetadataSectionType.Image, HelpText = "MetadataXmbcSettingsChapterMetadataImageThumbsHelpText", Advanced = true)]
        public bool ChapterImageThumb { get; set; }

        [FieldDefinition(5, Label = "MetadataSettingsSeriesImages", Type = FieldType.Checkbox, Section = MetadataSectionType.Image, HelpText = "fanart.jpg, poster.jpg, banner.jpg")]
        public bool SeriesImages { get; set; }

        [FieldDefinition(6, Label = "MetadataSettingsVolumeImages", Type = FieldType.Checkbox, Section = MetadataSectionType.Image, HelpText = "volume##-poster.jpg, volume##-banner.jpg, volume-specials-poster.jpg, volume-specials-banner.jpg")]
        public bool VolumeImages { get; set; }

        [FieldDefinition(7, Label = "MetadataSettingsChapterImages", Type = FieldType.Checkbox, Section = MetadataSectionType.Image, HelpText = "<filename>-thumb.jpg")]
        public bool ChapterImages { get; set; }

        public bool IsValid => true;

        public NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
