using NzbDrone.Core.Annotations;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Notifications.Komga
{
    public class KomgaSettings : LibraryScanSettingsBase<KomgaSettings>
    {
        private static readonly LibraryScanSettingsValidator<KomgaSettings> Validator = new();

        public KomgaSettings()
            : base(25600)
        {
        }

        [FieldDefinition(7, Label = "NotificationsKomgaSettingsLibraryId", HelpText = "NotificationsKomgaSettingsLibraryIdHelpText", Type = FieldType.Textbox, Advanced = true)]
        [FieldToken(TokenField.HelpText, "UseSsl", "serviceName", "Komga")]
        [FieldToken(TokenField.HelpText, "UrlBase", "connectionName", "Komga")]
        [FieldToken(TokenField.HelpText, "UrlBase", "url", "http://[host]:[port]/[urlBase]/api")]
        [FieldToken(TokenField.HelpText, "ApiKey", "serviceName", "Komga")]
        [FieldToken(TokenField.HelpText, "NotificationsSettingsUpdateLibrary", "serviceName", "Komga")]
        public string LibraryId { get; set; }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
