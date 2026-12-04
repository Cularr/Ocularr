using NzbDrone.Core.Annotations;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Notifications.LANraragi
{
    public class LANraragiSettings : LibraryScanSettingsBase<LANraragiSettings>
    {
        private static readonly LibraryScanSettingsValidator<LANraragiSettings> Validator = new();

        public LANraragiSettings()
            : base(3000)
        {
            GroupSeries = true;
        }

        [FieldDefinition(7, Label = "NotificationsLANraragiSettingsGroupSeries", HelpText = "NotificationsLANraragiSettingsGroupSeriesHelpText", Type = FieldType.Checkbox)]
        [FieldToken(TokenField.HelpText, "UseSsl", "serviceName", "LANraragi")]
        [FieldToken(TokenField.HelpText, "UrlBase", "connectionName", "LANraragi")]
        [FieldToken(TokenField.HelpText, "UrlBase", "url", "http://[host]:[port]/[urlBase]/api")]
        [FieldToken(TokenField.HelpText, "ApiKey", "serviceName", "LANraragi")]
        [FieldToken(TokenField.HelpText, "NotificationsSettingsUpdateLibrary", "serviceName", "LANraragi")]
        public bool GroupSeries { get; set; }

        [FieldDefinition(8, Label = "NotificationsLANraragiSettingsCleanDatabase", HelpText = "NotificationsLANraragiSettingsCleanDatabaseHelpText", Type = FieldType.Checkbox, Advanced = true)]
        public bool CleanDatabase { get; set; }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
