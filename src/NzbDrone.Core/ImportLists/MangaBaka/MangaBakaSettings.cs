using System;
using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.ImportLists.MangaBaka
{
    public class MangaBakaSettingsValidator : AbstractValidator<MangaBakaSettings>
    {
        public MangaBakaSettingsValidator()
        {
            RuleFor(c => c.BaseUrl).ValidRootUrl();
            RuleFor(c => c.AccessToken).NotEmpty()
                                       .OverridePropertyName("SignIn")
                                       .WithMessage("Must authenticate with MangaBaka");

            RuleFor(c => c.MinimumRating)
                .InclusiveBetween(0, 100)
                .WithMessage("Must be between 0 and 100");

            RuleFor(c => c.ListStatus).Custom((status, context) =>
            {
                if (!Enum.IsDefined(typeof(MangaBakaStatus), status))
                {
                    context.AddFailure($"Invalid status: {status}");
                }
            });
        }
    }

    public class MangaBakaSettings : ImportListSettingsBase<MangaBakaSettings>, IOAuthImportListSettings
    {
        private static readonly MangaBakaSettingsValidator Validator = new();

        public override string BaseUrl { get; set; } = "https://api.mangabaka.org";

        [FieldDefinition(0, Label = "ImportListsMangaBakaSettingsListStatus", Type = FieldType.Select, SelectOptions = typeof(MangaBakaStatus), HelpText = "ImportListsMangaBakaSettingsListStatusHelpText")]
        public int ListStatus { get; set; }

        [FieldDefinition(1, Label = "ImportListsMangaBakaSettingsRating", HelpText = "ImportListsMangaBakaSettingsRatingHelpText")]
        public int MinimumRating { get; set; }

        [FieldDefinition(0, Label = "ImportListsSettingsAccessToken", Type = FieldType.Textbox, Hidden = HiddenType.Hidden)]
        public string AccessToken { get; set; }

        [FieldDefinition(0, Label = "ImportListsSettingsRefreshToken", Type = FieldType.Textbox, Hidden = HiddenType.Hidden)]
        public string RefreshToken { get; set; }

        [FieldDefinition(0, Label = "ImportListsSettingsExpires", Type = FieldType.Textbox, Hidden = HiddenType.Hidden)]
        public DateTime Expires { get; set; }

        [FieldDefinition(99, Label = "ImportListsMangaBakaSettingsAuthenticateWithMangaBaka", Type = FieldType.OAuth)]
        public string SignIn { get; set; }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
