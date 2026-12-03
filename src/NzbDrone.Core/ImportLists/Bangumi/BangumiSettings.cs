using System;
using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.ImportLists.Bangumi
{
    public class BangumiSettingsValidator : AbstractValidator<BangumiSettings>
    {
        public BangumiSettingsValidator()
        {
            RuleFor(c => c.BaseUrl).ValidRootUrl();
            RuleFor(c => c.Username).NotEmpty().When(c => c.ListType == (int)BangumiListType.Collection);
            RuleFor(c => c.IndexId).GreaterThan(0).When(c => c.ListType == (int)BangumiListType.Index);

            RuleFor(c => c.ListType).Custom((listType, context) =>
            {
                if (!Enum.IsDefined(typeof(BangumiListType), listType))
                {
                    context.AddFailure($"Invalid list type: {listType}");
                }
            });

            RuleFor(c => c.ListStatus).Custom((status, context) =>
            {
                if (!Enum.IsDefined(typeof(BangumiStatus), status))
                {
                    context.AddFailure($"Invalid status: {status}");
                }
            });
        }
    }

    public class BangumiSettings : ImportListSettingsBase<BangumiSettings>
    {
        private static readonly BangumiSettingsValidator Validator = new();

        public override string BaseUrl { get; set; } = "https://api.bgm.tv/v0";

        [FieldDefinition(0, Label = "ImportListsBangumiSettingsListType", Type = FieldType.Select, SelectOptions = typeof(BangumiListType), HelpText = "ImportListsBangumiSettingsListTypeHelpText")]
        public int ListType { get; set; }

        [FieldDefinition(1, Label = "Username", HelpText = "ImportListsBangumiSettingsUsernameHelpText")]
        public string Username { get; set; }

        [FieldDefinition(2, Label = "ImportListsBangumiSettingsListStatus", Type = FieldType.Select, SelectOptions = typeof(BangumiStatus), HelpText = "ImportListsBangumiSettingsListStatusHelpText")]
        public int ListStatus { get; set; }

        [FieldDefinition(3, Label = "ImportListsBangumiSettingsIndexId", HelpText = "ImportListsBangumiSettingsIndexIdHelpText")]
        public int IndexId { get; set; }

        [FieldDefinition(0, Label = "ImportListsSettingsAccessToken", Type = FieldType.Textbox, Hidden = HiddenType.Hidden)]
        public string AccessToken { get; set; }

        [FieldDefinition(0, Label = "ImportListsSettingsRefreshToken", Type = FieldType.Textbox, Hidden = HiddenType.Hidden)]
        public string RefreshToken { get; set; }

        [FieldDefinition(0, Label = "ImportListsSettingsExpires", Type = FieldType.Textbox, Hidden = HiddenType.Hidden)]
        public DateTime Expires { get; set; }

        [FieldDefinition(99, Label = "ImportListsBangumiSettingsAuthenticateWithBangumi", Type = FieldType.OAuth, HelpText = "ImportListsBangumiSettingsAuthenticateWithBangumiHelpText")]
        public string SignIn { get; set; }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
