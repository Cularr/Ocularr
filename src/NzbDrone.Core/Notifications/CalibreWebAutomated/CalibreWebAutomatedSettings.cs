using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Validation;
using NzbDrone.Core.Validation.Paths;

namespace NzbDrone.Core.Notifications.CalibreWebAutomated
{
    public class CalibreWebAutomatedSettingsValidator : AbstractValidator<CalibreWebAutomatedSettings>
    {
        public CalibreWebAutomatedSettingsValidator()
        {
            RuleFor(c => c.IngestFolder).IsValidPath();
        }
    }

    public class CalibreWebAutomatedSettings : NotificationSettingsBase<CalibreWebAutomatedSettings>
    {
        private static readonly CalibreWebAutomatedSettingsValidator Validator = new();

        [FieldDefinition(0, Label = "NotificationsCalibreWebAutomatedSettingsIngestFolder", Type = FieldType.Path, HelpText = "NotificationsCalibreWebAutomatedSettingsIngestFolderHelpText")]
        public string IngestFolder { get; set; }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
