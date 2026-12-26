using System;
using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.ImportLists.Comick
{
    public class ComickSettingsValidator : AbstractValidator<ComickSettings>
    {
        public ComickSettingsValidator()
        {
            RuleFor(c => c.BaseUrl).ValidRootUrl();
            RuleFor(c => c.AccessToken).NotEmpty()
                                       .OverridePropertyName("SignIn")
                                       .WithMessage("Must authenticate with Comick");

            RuleFor(c => c.MinimumRating)
                .InclusiveBetween(0, 10)
                .WithMessage("Must be between 0 and 10");

            RuleFor(c => c.ListStatus).Custom((status, context) =>
            {
                if (!Enum.IsDefined(typeof(ComickStatus), status))
                {
                    context.AddFailure($"Invalid status: {status}");
                }
            });
        }
    }

    public class ComickSettings : ImportListSettingsBase<ComickSettings>, IOAuthImportListSettings
    {
        private static readonly ComickSettingsValidator Validator = new();

        public override string BaseUrl { get; set; } = "https://api.comick.dev";

        [FieldDefinition(0, Label = "ImportListsComickSettingsListStatus", Type = FieldType.Select, SelectOptions = typeof(ComickStatus), HelpText = "ImportListsComickSettingsListStatusHelpText")]
        public int ListStatus { get; set; }

        [FieldDefinition(1, Label = "ImportListsComickSettingsRating", HelpText = "ImportListsComickSettingsRatingHelpText")]
        public int MinimumRating { get; set; }

        [FieldDefinition(0, Label = "ImportListsSettingsAccessToken", Type = FieldType.Textbox, Hidden = HiddenType.Hidden)]
        public string AccessToken { get; set; }

        [FieldDefinition(0, Label = "ImportListsSettingsRefreshToken", Type = FieldType.Textbox, Hidden = HiddenType.Hidden)]
        public string RefreshToken { get; set; }

        [FieldDefinition(0, Label = "ImportListsSettingsExpires", Type = FieldType.Textbox, Hidden = HiddenType.Hidden)]
        public DateTime Expires { get; set; }

        [FieldDefinition(99, Label = "ImportListsComickSettingsAuthenticateWithComick", Type = FieldType.OAuth)]
        public string SignIn { get; set; }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
