using NzbDrone.Core.Validation;

namespace NzbDrone.Core.CustomFormats
{
    public class CoverToCoverSpecification : CustomFormatSpecificationBase
    {
        public override int Order => 16;
        public override string ImplementationName => "Cover to Cover (c2c)";

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult();
        }

        protected override bool IsSatisfiedByWithoutNegate(CustomFormatInput input)
        {
            return input.IsCoverToCover || (input.ChapterInfo?.CoverToCover ?? false);
        }
    }
}
