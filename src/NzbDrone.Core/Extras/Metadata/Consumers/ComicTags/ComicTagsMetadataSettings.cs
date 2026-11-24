using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Extras.Metadata.Consumers.ComicTags
{
    public class ComicTagsSettingsValidator : AbstractValidator<ComicTagsMetadataSettings>
    {
    }

    public class ComicTagsMetadataSettings : IProviderConfig
    {
        private static readonly ComicTagsSettingsValidator Validator = new();

        public ComicTagsMetadataSettings()
        {
            WriteMode = (int)ComicTagsWriteMode.NewFiles;
            WriteComicInfo = true;
        }

        [FieldDefinition(0, Label = "TagComicFilesWithMetadata", Type = FieldType.Select, SelectOptions = typeof(ComicTagsWriteMode), Section = MetadataSectionType.Metadata, HelpTextWarning = "WriteComicTagsHelpTextWarning")]
        public int WriteMode { get; set; }

        [FieldDefinition(1, Label = "ComicTagsTarget", Type = FieldType.Select, SelectOptions = typeof(ComicTagsTarget), Section = MetadataSectionType.Metadata, HelpText = "ComicTagsTargetHelpText")]
        public int Target { get; set; }

        [FieldDefinition(2, Label = "ComicTagsWriteComicInfo", Type = FieldType.Checkbox, Section = MetadataSectionType.Metadata, HelpText = "ComicTagsWriteComicInfoHelpText")]
        public bool WriteComicInfo { get; set; }

        [FieldDefinition(3, Label = "ComicTagsWriteMetronInfo", Type = FieldType.Checkbox, Section = MetadataSectionType.Metadata, HelpText = "ComicTagsWriteMetronInfoHelpText")]
        public bool WriteMetronInfo { get; set; }

        [FieldDefinition(4, Label = "ComicTagsExistingFormatsOnly", Type = FieldType.Checkbox, Section = MetadataSectionType.Metadata, HelpText = "ComicTagsExistingFormatsOnlyHelpText")]
        public bool ExistingFormatsOnly { get; set; }

        [FieldDefinition(5, Label = "ScrubExistingTags", Type = FieldType.Checkbox, Section = MetadataSectionType.Metadata, HelpText = "ScrubComicTagsHelpText")]
        public bool Scrub { get; set; }

        public bool IsValid => true;

        public string GetLinkSeparator()
        {
            return Target == (int)ComicTagsTarget.Kavita ? ComicTagMapper.CommaSeparator : ComicTagMapper.SpaceSeparator;
        }

        public NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
