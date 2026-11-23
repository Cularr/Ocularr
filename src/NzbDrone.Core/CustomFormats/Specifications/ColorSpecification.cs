using System;
using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.CustomFormats
{
    public class ColorSpecificationValidator : AbstractValidator<ColorSpecification>
    {
        public ColorSpecificationValidator()
        {
            RuleFor(c => c.Value).Custom((color, context) =>
            {
                if (!Enum.IsDefined(typeof(ComicColor), color))
                {
                    context.AddFailure($"Invalid color condition value: {color}");
                }
            });
        }
    }

    public class ColorSpecification : CustomFormatSpecificationBase
    {
        private static readonly ColorSpecificationValidator Validator = new();

        public override int Order => 11;
        public override string ImplementationName => "Color";

        [FieldDefinition(1, Label = "CustomFormatsSpecificationColor", Type = FieldType.Select, SelectOptions = typeof(ComicColor))]
        public int Value { get; set; } = (int)ComicColor.Color;

        protected override bool IsSatisfiedByWithoutNegate(CustomFormatInput input)
        {
            if (input.ColorProfile != ComicColorProfile.Unknown)
            {
                return (ComicColor)Value switch
                {
                    ComicColor.Grayscale => input.ColorProfile == ComicColorProfile.Grayscale,
                    ComicColor.PartialColor => input.ColorProfile == ComicColorProfile.PartialColor,
                    _ => input.ColorProfile is not (ComicColorProfile.Grayscale or ComicColorProfile.PartialColor)
                };
            }

            return (ComicColor)Value == ComicColor.Color && (input.ChapterInfo?.ColoredEdition ?? false);
        }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
