using NzbDrone.Common.Extensions;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.CustomFormats
{
    public class SeriesReleaseGroupSpecification : CustomFormatSpecificationBase
    {
        public override int Order => 12;
        public override string ImplementationName => "Series Release Group";

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult();
        }

        protected override bool IsSatisfiedByWithoutNegate(CustomFormatInput input)
        {
            return input.SeriesReleaseGroup.IsNotNullOrWhiteSpace() &&
                   input.SeriesReleaseGroup.EqualsIgnoreCase(input.ChapterInfo?.ReleaseGroup);
        }
    }
}
