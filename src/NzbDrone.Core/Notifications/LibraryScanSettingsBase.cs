using FluentValidation;
using Newtonsoft.Json;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Notifications
{
    public class LibraryScanSettingsValidator<TSettings> : AbstractValidator<TSettings>
        where TSettings : LibraryScanSettingsBase<TSettings>
    {
        public LibraryScanSettingsValidator()
        {
            RuleFor(c => c.Host).ValidHost();
            RuleFor(c => c.Port).InclusiveBetween(1, 65535);
            RuleFor(c => c.ApiKey).NotEmpty();
            RuleFor(c => c.UrlBase).ValidUrlBase();
        }
    }

    public abstract class LibraryScanSettingsBase<TSettings> : NotificationSettingsBase<TSettings>
        where TSettings : LibraryScanSettingsBase<TSettings>
    {
        protected LibraryScanSettingsBase(int port)
        {
            Port = port;
            UpdateLibrary = true;
        }

        [FieldDefinition(0, Label = "Host")]
        public string Host { get; set; }

        [FieldDefinition(1, Label = "Port")]
        public int Port { get; set; }

        [FieldDefinition(2, Label = "UseSsl", Type = FieldType.Checkbox, HelpText = "NotificationsSettingsUseSslHelpText")]
        public bool UseSsl { get; set; }

        [FieldDefinition(3, Label = "UrlBase", Type = FieldType.Textbox, Advanced = true, HelpText = "ConnectionSettingsUrlBaseHelpText")]
        public string UrlBase { get; set; }

        [FieldDefinition(4, Label = "ApiKey", Privacy = PrivacyLevel.ApiKey, HelpText = "NotificationsLibraryScanSettingsApiKeyHelpText")]
        public string ApiKey { get; set; }

        [FieldDefinition(5, Label = "NotificationsSettingsUpdateLibrary", HelpText = "NotificationsLibraryScanSettingsUpdateLibraryHelpText", Type = FieldType.Checkbox)]
        public bool UpdateLibrary { get; set; }

        [FieldDefinition(6, Label = "NotificationsLibraryScanSettingsScanAllLibraries", HelpText = "NotificationsLibraryScanSettingsScanAllLibrariesHelpText", Type = FieldType.Checkbox, Advanced = true)]
        public bool ScanAllLibraries { get; set; }

        [JsonIgnore]
        public string Address => $"{Host.ToUrlHost()}:{Port}{UrlBase}";

        [JsonIgnore]
        public string BaseUrl => $"{(UseSsl ? "https" : "http")}://{Address}";

        public bool IsValid => !string.IsNullOrWhiteSpace(Host) && Port > 0;
    }
}
