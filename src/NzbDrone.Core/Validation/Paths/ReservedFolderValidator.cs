using FluentValidation.Validators;
using NzbDrone.Core.RootFolders;

namespace NzbDrone.Core.Validation.Paths
{
    public class ReservedFolderValidator : PropertyValidator
    {
        protected override string GetDefaultMessageTemplate() => "Path '{path}' is inside a reserved folder";

        protected override bool IsValid(PropertyValidatorContext context)
        {
            if (context.PropertyValue == null)
            {
                return true;
            }

            context.MessageFormatter.AppendArgument("path", context.PropertyValue.ToString());

            return !ReservedFolders.IsInsideReserved(context.PropertyValue.ToString());
        }
    }
}
