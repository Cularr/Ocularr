using NzbDrone.Common.Extensions;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.CustomFormats
{
    public class EditionReleaseGroupSpecification : CustomFormatSpecificationBase
    {
        public override int Order => 12;
        public override string ImplementationName => "Edition Release Group";

        [FieldDefinition(1, Label = "Mode", Type = FieldType.Select, SelectOptions = typeof(EditionReleaseGroupMode))]
        public int Value { get; set; }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult();
        }

        protected override bool IsSatisfiedByWithoutNegate(CustomFormatInput input)
        {
            var editionReleaseGroup = input.EditionReleaseGroup?.Invoke((EditionReleaseGroupMode)Value);

            return editionReleaseGroup.IsNotNullOrWhiteSpace() &&
                   editionReleaseGroup.EqualsIgnoreCase(input.ChapterInfo?.ReleaseGroup);
        }
    }
}
