using System;
using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.ImportLists.Kitsu
{
    public class KitsuSettingsValidator : AbstractValidator<KitsuSettings>
    {
        public KitsuSettingsValidator()
        {
            RuleFor(c => c.BaseUrl).ValidRootUrl();
            RuleFor(c => c.Username).NotEmpty();

            RuleFor(c => c.ListStatus).Custom((status, context) =>
            {
                if (!Enum.IsDefined(typeof(KitsuStatus), status))
                {
                    context.AddFailure($"Invalid status: {status}");
                }
            });

            RuleFor(c => c.MinimumRating)
                .InclusiveBetween(0, 20)
                .WithMessage("Must be between 0 and 20");
        }
    }

    public class KitsuSettings : ImportListSettingsBase<KitsuSettings>
    {
        private static readonly KitsuSettingsValidator Validator = new();

        public override string BaseUrl { get; set; } = "https://kitsu.app/api/edge";

        [FieldDefinition(0, Label = "Username", HelpText = "ImportListsKitsuSettingsUsernameHelpText")]
        public string Username { get; set; }

        [FieldDefinition(1, Label = "ImportListsKitsuSettingsListStatus", Type = FieldType.Select, SelectOptions = typeof(KitsuStatus), HelpText = "ImportListsKitsuSettingsListStatusHelpText")]
        public int ListStatus { get; set; }

        [FieldDefinition(2, Label = "ImportListsKitsuSettingsRating", HelpText = "ImportListsKitsuSettingsRatingHelpText")]
        public int MinimumRating { get; set; }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
