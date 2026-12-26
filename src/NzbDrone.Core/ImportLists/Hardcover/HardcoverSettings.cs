using System;
using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.ImportLists.Hardcover
{
    public class HardcoverSettingsValidator : AbstractValidator<HardcoverSettings>
    {
        public HardcoverSettingsValidator()
        {
            RuleFor(c => c.BaseUrl).ValidRootUrl();
            RuleFor(c => c.AccessToken).NotEmpty()
                                       .OverridePropertyName("SignIn")
                                       .WithMessage("Must authenticate with Hardcover");

            RuleFor(c => c.ListStatus).Custom((status, context) =>
            {
                if (!Enum.IsDefined(typeof(HardcoverStatus), status))
                {
                    context.AddFailure($"Invalid status: {status}");
                }
            });
        }
    }

    public class HardcoverSettings : ImportListSettingsBase<HardcoverSettings>, IOAuthImportListSettings
    {
        private static readonly HardcoverSettingsValidator Validator = new();

        public override string BaseUrl { get; set; } = "https://api.hardcover.app";

        [FieldDefinition(0, Label = "ImportListsHardcoverSettingsListStatus", Type = FieldType.Select, SelectOptions = typeof(HardcoverStatus), HelpText = "ImportListsHardcoverSettingsListStatusHelpText")]
        public int ListStatus { get; set; }

        [FieldDefinition(1, Label = "ImportListsHardcoverSettingsGraphicNovelsOnly", Type = FieldType.Checkbox, HelpText = "ImportListsHardcoverSettingsGraphicNovelsOnlyHelpText")]
        public bool GraphicNovelsOnly { get; set; } = true;

        [FieldDefinition(0, Label = "ImportListsSettingsAccessToken", Type = FieldType.Textbox, Hidden = HiddenType.Hidden)]
        public string AccessToken { get; set; }

        [FieldDefinition(0, Label = "ImportListsSettingsRefreshToken", Type = FieldType.Textbox, Hidden = HiddenType.Hidden)]
        public string RefreshToken { get; set; }

        [FieldDefinition(0, Label = "ImportListsSettingsExpires", Type = FieldType.Textbox, Hidden = HiddenType.Hidden)]
        public DateTime Expires { get; set; }

        [FieldDefinition(99, Label = "ImportListsHardcoverSettingsAuthenticateWithHardcover", Type = FieldType.OAuth)]
        public string SignIn { get; set; }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
