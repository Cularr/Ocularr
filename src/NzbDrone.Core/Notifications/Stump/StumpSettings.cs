using FluentValidation;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Notifications.Stump
{
    public class StumpSettingsValidator : AbstractValidator<StumpSettings>
    {
        public StumpSettingsValidator()
        {
            Include(new LibraryScanSettingsValidator<StumpSettings>());
            RuleFor(c => c.MapFrom).NotEmpty().Unless(c => c.MapTo.IsNullOrWhiteSpace());
            RuleFor(c => c.MapTo).NotEmpty().Unless(c => c.MapFrom.IsNullOrWhiteSpace());
        }
    }

    public class StumpSettings : LibraryScanSettingsBase<StumpSettings>
    {
        private static readonly StumpSettingsValidator Validator = new();

        public StumpSettings()
            : base(10801)
        {
        }

        [FieldDefinition(7, Label = "NotificationsSettingsUpdateMapPathsFrom", HelpText = "NotificationsSettingsUpdateMapPathsFromSeriesHelpText", Type = FieldType.Textbox)]
        [FieldToken(TokenField.HelpText, "NotificationsSettingsUpdateMapPathsFrom", "serviceName", "Stump")]
        [FieldToken(TokenField.HelpText, "UseSsl", "serviceName", "Stump")]
        [FieldToken(TokenField.HelpText, "UrlBase", "connectionName", "Stump")]
        [FieldToken(TokenField.HelpText, "UrlBase", "url", "http://[host]:[port]/[urlBase]/api")]
        [FieldToken(TokenField.HelpText, "ApiKey", "serviceName", "Stump")]
        [FieldToken(TokenField.HelpText, "NotificationsSettingsUpdateLibrary", "serviceName", "Stump")]
        public string MapFrom { get; set; }

        [FieldDefinition(8, Label = "NotificationsSettingsUpdateMapPathsTo", HelpText = "NotificationsSettingsUpdateMapPathsToSeriesHelpText", Type = FieldType.Textbox)]
        [FieldToken(TokenField.HelpText, "NotificationsSettingsUpdateMapPathsTo", "serviceName", "Stump")]
        public string MapTo { get; set; }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
