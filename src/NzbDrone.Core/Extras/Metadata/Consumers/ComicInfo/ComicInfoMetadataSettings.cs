using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Extras.Metadata.Consumers.ComicInfo
{
    public class ComicInfoSettingsValidator : AbstractValidator<ComicInfoMetadataSettings>
    {
    }

    public class ComicInfoMetadataSettings : IProviderConfig
    {
        private static readonly ComicInfoSettingsValidator Validator = new();

        public ComicInfoMetadataSettings()
        {
            ChapterMetadata = true;
        }

        [FieldDefinition(0, Label = "MetadataSettingsChapterMetadata", Type = FieldType.Checkbox, Section = MetadataSectionType.Metadata, HelpText = "MetadataSettingsChapterMetadataHelpText")]
        public bool ChapterMetadata { get; set; }

        public bool IsValid => true;

        public NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
