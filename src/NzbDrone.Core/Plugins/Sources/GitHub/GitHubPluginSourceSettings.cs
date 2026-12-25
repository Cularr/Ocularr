using FluentValidation;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Plugins.Sources.GitHub
{
    public class GitHubPluginSourceSettingsValidator : AbstractValidator<GitHubPluginSourceSettings>
    {
        public GitHubPluginSourceSettingsValidator()
        {
            RuleFor(c => c.RepositoryUrl).Must(r => GitHubPluginSource.ParseRepository(r).Owner != null)
                .WithMessage("Must be a GitHub repository URL like https://github.com/owner/repo or repo@owner");
            RuleFor(c => c.RepositoryUrl).Must(r => GitHubPluginSource.ParseRepository(r).Tree == null)
                .When(c => GitHubPluginSource.ParseRepository(c.RepositoryUrl).Owner != null)
                .WithMessage("Enter the repository only, choose the branch in the Branch field");
            RuleFor(c => c.Branch).Matches(@"^[^\s]{1,255}$").When(c => c.Branch.IsNotNullOrWhiteSpace());
            RuleFor(c => c.ApiUrl).ValidRootUrl().Must(PluginReleaseRules.IsSecureUrl).WithMessage("Must use HTTPS");
        }
    }

    public class GitHubPluginSourceSettings : IProviderConfig
    {
        private static readonly GitHubPluginSourceSettingsValidator Validator = new();

        [FieldDefinition(0, Label = "PluginSourceSettingsRepository", HelpText = "PluginSourceSettingsRepositoryHelpText")]
        public string RepositoryUrl { get; set; }

        [FieldDefinition(1, Label = "PluginSourceSettingsBranch", HelpText = "PluginSourceSettingsBranchHelpText", Type = FieldType.Select, SelectOptionsProviderAction = "getBranches")]
        public string Branch { get; set; } = string.Empty;

        [FieldDefinition(2, Label = "PluginSourceSettingsToken", HelpText = "PluginSourceSettingsTokenHelpText", Privacy = PrivacyLevel.ApiKey, Advanced = true)]
        public string Token { get; set; }

        [FieldDefinition(3, Label = "PluginSourceSettingsApiUrl", HelpText = "PluginSourceSettingsApiUrlHelpText", Advanced = true)]
        public string ApiUrl { get; set; } = "https://api.github.com";

        [FieldDefinition(4, Label = "PluginSourceSettingsIncludePrerelease", HelpText = "PluginSourceSettingsGitHubIncludePrereleaseHelpText", Type = FieldType.Checkbox, Advanced = true)]
        public bool IncludePrerelease { get; set; }

        public NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
