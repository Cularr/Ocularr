using NzbDrone.Core.Validation;

namespace NzbDrone.Core.CustomFormats
{
    public class EditedSpecification : CustomFormatSpecificationBase
    {
        public override int Order => 17;
        public override string ImplementationName => "Edited (ED)";

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult();
        }

        protected override bool IsSatisfiedByWithoutNegate(CustomFormatInput input)
        {
            return input.ChapterInfo?.Edited ?? false;
        }
    }
}
