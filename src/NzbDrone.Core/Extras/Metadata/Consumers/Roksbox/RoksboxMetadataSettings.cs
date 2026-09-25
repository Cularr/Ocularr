using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Extras.Metadata.Consumers.Roksbox
{
    public class RoksboxSettingsValidator : AbstractValidator<RoksboxMetadataSettings>
    {
    }

    public class RoksboxMetadataSettings : IProviderConfig
    {
        private static readonly RoksboxSettingsValidator Validator = new RoksboxSettingsValidator();

        public RoksboxMetadataSettings()
        {
            ChapterMetadata = true;
            SeriesImages = true;
            VolumeImages = true;
            ChapterImages = true;
        }

        [FieldDefinition(0, Label = "MetadataSettingsChapterMetadata", Type = FieldType.Checkbox, Section = MetadataSectionType.Metadata, HelpText = "Volume##\\filename.xml")]
        public bool ChapterMetadata { get; set; }

        [FieldDefinition(1, Label = "MetadataSettingsSeriesImages", Type = FieldType.Checkbox, Section = MetadataSectionType.Image, HelpText = "Series Title.jpg")]
        public bool SeriesImages { get; set; }

        [FieldDefinition(2, Label = "MetadataSettingsVolumeImages", Type = FieldType.Checkbox, Section = MetadataSectionType.Image, HelpText = "Volume ##.jpg")]
        public bool VolumeImages { get; set; }

        [FieldDefinition(3, Label = "MetadataSettingsChapterImages", Type = FieldType.Checkbox, Section = MetadataSectionType.Image, HelpText = "Volume##\\filename.jpg")]
        public bool ChapterImages { get; set; }

        public bool IsValid => true;

        public NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
