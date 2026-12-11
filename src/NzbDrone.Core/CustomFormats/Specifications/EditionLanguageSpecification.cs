using NzbDrone.Core.Languages;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.CustomFormats
{
    public class EditionLanguageSpecification : CustomFormatSpecificationBase
    {
        public override int Order => 18;
        public override string ImplementationName => "Edition Language";

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult();
        }

        protected override bool IsSatisfiedByWithoutNegate(CustomFormatInput input)
        {
            var language = input.EditionLanguage?.Value;

            return language != null && language != Language.Unknown && (input.Languages?.Contains(language) ?? false);
        }
    }
}
