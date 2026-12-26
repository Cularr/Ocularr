using System;
using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.ImportLists.AniSearch
{
    public class AniSearchSettingsValidator : AbstractValidator<AniSearchSettings>
    {
        public AniSearchSettingsValidator()
        {
            RuleFor(c => c.BaseUrl).ValidRootUrl();
            RuleFor(c => c.AccessToken).NotEmpty()
                                       .OverridePropertyName("SignIn")
                                       .WithMessage("Must authenticate with aniSearch");

            RuleFor(c => c.RefreshToken).NotEmpty()
                                        .OverridePropertyName("SignIn")
                                        .WithMessage("Must authenticate with aniSearch");

            RuleFor(c => c.ListStatus).Custom((status, context) =>
            {
                if (!Enum.IsDefined(typeof(AniSearchStatus), status))
                {
                    context.AddFailure($"Invalid status: {status}");
                }
            });
        }
    }

    public class AniSearchSettings : ImportListSettingsBase<AniSearchSettings>, IOAuthImportListSettings
    {
        private static readonly AniSearchSettingsValidator Validator = new();

        public override string BaseUrl { get; set; } = "https://api.anisearch.com/v1";

        [FieldDefinition(0, Label = "ImportListsAniSearchSettingsListStatus", Type = FieldType.Select, SelectOptions = typeof(AniSearchStatus), HelpText = "ImportListsAniSearchSettingsListStatusHelpText")]
        public int ListStatus { get; set; }

        [FieldDefinition(0, Label = "ImportListsSettingsAccessToken", Type = FieldType.Textbox, Hidden = HiddenType.Hidden)]
        public string AccessToken { get; set; }

        [FieldDefinition(0, Label = "ImportListsSettingsRefreshToken", Type = FieldType.Textbox, Hidden = HiddenType.Hidden)]
        public string RefreshToken { get; set; }

        [FieldDefinition(0, Label = "ImportListsSettingsExpires", Type = FieldType.Textbox, Hidden = HiddenType.Hidden)]
        public DateTime Expires { get; set; }

        [FieldDefinition(99, Label = "ImportListsAniSearchSettingsAuthenticateWithAniSearch", Type = FieldType.OAuth)]
        public string SignIn { get; set; }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
