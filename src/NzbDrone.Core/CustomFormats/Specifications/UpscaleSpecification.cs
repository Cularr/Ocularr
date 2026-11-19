using NzbDrone.Core.Validation;

namespace NzbDrone.Core.CustomFormats
{
    public class UpscaleSpecification : CustomFormatSpecificationBase
    {
        public override int Order => 14;
        public override string ImplementationName => "Upscaled";

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult();
        }

        protected override bool IsSatisfiedByWithoutNegate(CustomFormatInput input)
        {
            return input.IsUpscaled || (input.ChapterInfo?.Upscaled ?? false);
        }
    }
}
