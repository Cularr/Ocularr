using FluentValidation;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Notifications.Kavita
{
    public class KavitaSettingsValidator : AbstractValidator<KavitaSettings>
    {
        public KavitaSettingsValidator()
        {
            Include(new LibraryScanSettingsValidator<KavitaSettings>());
            RuleFor(c => c.MapFrom).NotEmpty().Unless(c => c.MapTo.IsNullOrWhiteSpace());
            RuleFor(c => c.MapTo).NotEmpty().Unless(c => c.MapFrom.IsNullOrWhiteSpace());
        }
    }

    public class KavitaSettings : LibraryScanSettingsBase<KavitaSettings>
    {
        private static readonly KavitaSettingsValidator Validator = new();

        public KavitaSettings()
            : base(5000)
        {
        }

        [FieldDefinition(7, Label = "NotificationsSettingsUpdateMapPathsFrom", HelpText = "NotificationsSettingsUpdateMapPathsFromSeriesHelpText", Type = FieldType.Textbox, Advanced = true)]
        [FieldToken(TokenField.HelpText, "NotificationsSettingsUpdateMapPathsFrom", "serviceName", "Kavita")]
        [FieldToken(TokenField.HelpText, "UseSsl", "serviceName", "Kavita")]
        [FieldToken(TokenField.HelpText, "UrlBase", "connectionName", "Kavita")]
        [FieldToken(TokenField.HelpText, "UrlBase", "url", "http://[host]:[port]/[urlBase]/api")]
        [FieldToken(TokenField.HelpText, "ApiKey", "serviceName", "Kavita")]
        [FieldToken(TokenField.HelpText, "NotificationsSettingsUpdateLibrary", "serviceName", "Kavita")]
        public string MapFrom { get; set; }

        [FieldDefinition(8, Label = "NotificationsSettingsUpdateMapPathsTo", HelpText = "NotificationsSettingsUpdateMapPathsToSeriesHelpText", Type = FieldType.Textbox, Advanced = true)]
        [FieldToken(TokenField.HelpText, "NotificationsSettingsUpdateMapPathsTo", "serviceName", "Kavita")]
        public string MapTo { get; set; }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
