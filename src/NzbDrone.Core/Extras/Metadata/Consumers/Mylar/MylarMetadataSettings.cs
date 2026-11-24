using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Extras.Metadata.Consumers.Mylar
{
    public class MylarSettingsValidator : AbstractValidator<MylarMetadataSettings>
    {
    }

    public class MylarMetadataSettings : IProviderConfig
    {
        private static readonly MylarSettingsValidator Validator = new();

        public MylarMetadataSettings()
        {
            SeriesMetadata = true;
            SeriesImages = true;
            VolumeCovers = true;
        }

        [FieldDefinition(0, Label = "MetadataSettingsSeriesMetadata", Type = FieldType.Checkbox, Section = MetadataSectionType.Metadata, HelpText = "series.json")]
        public bool SeriesMetadata { get; set; }

        [FieldDefinition(1, Label = "MetadataSettingsSeriesImages", Type = FieldType.Checkbox, Section = MetadataSectionType.Image, HelpText = "poster.jpg")]
        public bool SeriesImages { get; set; }

        [FieldDefinition(2, Label = "MetadataSettingsVolumeCovers", Type = FieldType.Checkbox, Section = MetadataSectionType.Image, HelpText = "MetadataSettingsVolumeCoversHelpText")]
        public bool VolumeCovers { get; set; }

        public bool IsValid => true;

        public NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
