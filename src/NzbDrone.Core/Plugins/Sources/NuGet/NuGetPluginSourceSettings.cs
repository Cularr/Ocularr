using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Plugins.Sources.NuGet
{
    public class NuGetPluginSourceSettingsValidator : AbstractValidator<NuGetPluginSourceSettings>
    {
        public NuGetPluginSourceSettingsValidator()
        {
            RuleFor(c => c.FeedUrl).ValidRootUrl().Must(PluginReleaseRules.IsSecureUrl).WithMessage("Must use HTTPS");
            RuleFor(c => c.PackageId).Must(PluginReleaseRules.IsSafeName).WithMessage("Must be a valid NuGet package ID");
        }
    }

    public class NuGetPluginSourceSettings : IProviderConfig
    {
        private static readonly NuGetPluginSourceSettingsValidator Validator = new();

        [FieldDefinition(0, Label = "PluginSourceSettingsFeedUrl", HelpText = "PluginSourceSettingsFeedUrlHelpText")]
        public string FeedUrl { get; set; } = "https://api.nuget.org/v3/index.json";

        [FieldDefinition(1, Label = "PluginSourceSettingsPackageId", HelpText = "PluginSourceSettingsPackageIdHelpText")]
        public string PackageId { get; set; }

        [FieldDefinition(2, Label = "Username", Advanced = true)]
        public string Username { get; set; }

        [FieldDefinition(3, Label = "Password", HelpText = "PluginSourceSettingsPasswordHelpText", Type = FieldType.Password, Privacy = PrivacyLevel.Password, Advanced = true)]
        public string Password { get; set; }

        [FieldDefinition(4, Label = "PluginSourceSettingsIncludePrerelease", HelpText = "PluginSourceSettingsIncludePrereleaseHelpText", Type = FieldType.Checkbox, Advanced = true)]
        public bool IncludePrerelease { get; set; }

        public NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
