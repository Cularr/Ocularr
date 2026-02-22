using FluentValidation;
using Newtonsoft.Json;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Notifications.Komga
{
    public class KomgaSettingsValidator : AbstractValidator<KomgaSettings>
    {
        public KomgaSettingsValidator()
        {
            RuleFor(c => c.Host).ValidHost();
            RuleFor(c => c.Port).InclusiveBetween(1, 65535);
            RuleFor(c => c.ApiKey).NotEmpty();
            RuleFor(c => c.UrlBase).ValidUrlBase();
        }
    }

    public class KomgaSettings : NotificationSettingsBase<KomgaSettings>
    {
        private static readonly KomgaSettingsValidator Validator = new();

        public KomgaSettings()
        {
            Port = 25600;
            UpdateLibrary = true;
        }

        [FieldDefinition(0, Label = "Host")]
        public string Host { get; set; }

        [FieldDefinition(1, Label = "Port")]
        public int Port { get; set; }

        [FieldDefinition(2, Label = "UseSsl", Type = FieldType.Checkbox, HelpText = "NotificationsSettingsUseSslHelpText")]
        [FieldToken(TokenField.HelpText, "UseSsl", "serviceName", "Komga")]
        public bool UseSsl { get; set; }

        [FieldDefinition(3, Label = "UrlBase", Type = FieldType.Textbox, Advanced = true, HelpText = "ConnectionSettingsUrlBaseHelpText")]
        [FieldToken(TokenField.HelpText, "UrlBase", "connectionName", "Komga")]
        [FieldToken(TokenField.HelpText, "UrlBase", "url", "http://[host]:[port]/[urlBase]/api")]
        public string UrlBase { get; set; }

        [FieldDefinition(4, Label = "ApiKey", Privacy = PrivacyLevel.ApiKey, HelpText = "NotificationsKomgaSettingsApiKeyHelpText")]
        public string ApiKey { get; set; }

        [FieldDefinition(5, Label = "NotificationsSettingsUpdateLibrary", HelpText = "NotificationsKomgaSettingsUpdateLibraryHelpText", Type = FieldType.Checkbox)]
        public bool UpdateLibrary { get; set; }

        [FieldDefinition(6, Label = "NotificationsKomgaSettingsScanAllLibraries", HelpText = "NotificationsKomgaSettingsScanAllLibrariesHelpText", Type = FieldType.Checkbox, Advanced = true)]
        public bool ScanAllLibraries { get; set; }

        [FieldDefinition(7, Label = "NotificationsKomgaSettingsLibraryId", HelpText = "NotificationsKomgaSettingsLibraryIdHelpText", Type = FieldType.Textbox, Advanced = true)]
        public string LibraryId { get; set; }

        [JsonIgnore]
        public string Address => $"{Host.ToUrlHost()}:{Port}{UrlBase}";

        public bool IsValid => !string.IsNullOrWhiteSpace(Host) && Port > 0;

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
