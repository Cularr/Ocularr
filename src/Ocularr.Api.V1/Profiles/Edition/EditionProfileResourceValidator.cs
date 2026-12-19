using FluentValidation;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Profiles.Editions;

namespace Ocularr.Api.V1.Profiles.Edition;

public class EditionProfileResourceValidator : AbstractValidator<EditionProfileResource>
{
    public EditionProfileResourceValidator()
    {
        RuleFor(d => d.Items)
            .Must(items => items.Select(i => i.Type).Order().SequenceEqual(Enum.GetValues<EditionProfileItemType>().Order()))
            .WithMessage("Each criterion must be listed once");

        RuleFor(d => d.Items)
            .Must(items => items.Any(i => i.Allowed))
            .WithMessage("At least one criterion should be enabled");

        RuleForEach(d => d.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Monitor).IsInEnum();
            item.RuleForEach(i => i.Values)
                .Must((i, value) => IsKnownValue(i.Type, value))
                .WithMessage("Unknown value '{PropertyValue}'");
        });
    }

    private static bool IsKnownValue(EditionProfileItemType type, string value)
    {
        if (value == EditionProfileItem.Others)
        {
            return type != EditionProfileItemType.MostVolumes;
        }

        return type switch
        {
            EditionProfileItemType.Ordering => value is EditionProfileItem.SeriesType or "hierarchical" or "sequential" or "chronological",
            EditionProfileItemType.Language => value is EditionProfileItem.OriginalLanguage or EditionProfileItem.MetadataLanguage || Language.All.Any(l => l.Id > 0 && l.Id.ToString() == value),
            EditionProfileItemType.Edition => value.IsNotNullOrWhiteSpace(),
            EditionProfileItemType.Format => value is "paperback" or "digital" or "hardcover" or "print",
            _ => false
        };
    }
}
