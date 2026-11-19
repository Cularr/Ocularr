using NzbDrone.Core.Validation;

namespace NzbDrone.Core.CustomFormats
{
    public class WebtoonSpecification : CustomFormatSpecificationBase
    {
        public override int Order => 15;
        public override string ImplementationName => "Webtoon";

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult();
        }

        protected override bool IsSatisfiedByWithoutNegate(CustomFormatInput input)
        {
            return input.IsWebtoon ?? input.ChapterInfo?.Webtoon ?? false;
        }
    }
}
