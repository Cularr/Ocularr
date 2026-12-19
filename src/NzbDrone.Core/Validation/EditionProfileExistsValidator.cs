using FluentValidation.Validators;
using NzbDrone.Core.Profiles.Editions;

namespace NzbDrone.Core.Validation
{
    public class EditionProfileExistsValidator : PropertyValidator
    {
        private readonly IEditionProfileService _editionProfileService;

        public EditionProfileExistsValidator(IEditionProfileService editionProfileService)
        {
            _editionProfileService = editionProfileService;
        }

        protected override string GetDefaultMessageTemplate() => "Edition Profile does not exist";

        protected override bool IsValid(PropertyValidatorContext context)
        {
            if (context?.PropertyValue == null || (int)context.PropertyValue == 0)
            {
                return true;
            }

            return _editionProfileService.Exists((int)context.PropertyValue);
        }
    }
}
