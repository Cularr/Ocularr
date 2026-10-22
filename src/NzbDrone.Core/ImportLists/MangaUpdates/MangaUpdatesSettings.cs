using System;
using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.ImportLists.MangaUpdates
{
    public class MangaUpdatesSettingsValidator : AbstractValidator<MangaUpdatesSettings>
    {
        public MangaUpdatesSettingsValidator()
        {
            RuleFor(c => c.BaseUrl).ValidRootUrl();
            RuleFor(c => c.Username).NotEmpty();
            RuleFor(c => c.Password).NotEmpty();

            RuleFor(c => c.ListType).Custom((list, context) =>
            {
                if (!Enum.IsDefined(typeof(MangaUpdatesList), list))
                {
                    context.AddFailure($"Invalid list: {list}");
                }
            });

            RuleFor(c => c.CustomListId).GreaterThanOrEqualTo(0);

            RuleFor(c => c.MinimumRating)
                .InclusiveBetween(0, 10)
                .WithMessage("Must be between 0 and 10");
        }
    }

    public class MangaUpdatesSettings : ImportListSettingsBase<MangaUpdatesSettings>
    {
        private static readonly MangaUpdatesSettingsValidator Validator = new();

        public override string BaseUrl { get; set; } = "https://api.mangaupdates.com/v1";

        [FieldDefinition(0, Label = "Username")]
        public string Username { get; set; }

        [FieldDefinition(1, Label = "Password", Type = FieldType.Password, Privacy = PrivacyLevel.Password)]
        public string Password { get; set; }

        [FieldDefinition(2, Label = "ImportListsMangaUpdatesSettingsList", Type = FieldType.Select, SelectOptions = typeof(MangaUpdatesList), HelpText = "ImportListsMangaUpdatesSettingsListHelpText")]
        public int ListType { get; set; }

        [FieldDefinition(3, Label = "ImportListsMangaUpdatesSettingsCustomListId", HelpText = "ImportListsMangaUpdatesSettingsCustomListIdHelpText", Advanced = true)]
        public long CustomListId { get; set; }

        [FieldDefinition(4, Label = "ImportListsMangaUpdatesSettingsRating", HelpText = "ImportListsMangaUpdatesSettingsRatingHelpText")]
        public int MinimumRating { get; set; }

        public long ListId => CustomListId > 0 ? CustomListId : ListType;

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
