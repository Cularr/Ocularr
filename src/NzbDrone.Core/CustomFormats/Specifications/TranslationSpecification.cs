using System;
using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.CustomFormats
{
    public class TranslationSpecificationValidator : AbstractValidator<TranslationSpecification>
    {
        public TranslationSpecificationValidator()
        {
            RuleFor(c => c.Value).Custom((translation, context) =>
            {
                if (!Enum.IsDefined(typeof(ComicTranslation), translation))
                {
                    context.AddFailure($"Invalid translation condition value: {translation}");
                }
            });
        }
    }

    public class TranslationSpecification : CustomFormatSpecificationBase
    {
        private static readonly TranslationSpecificationValidator Validator = new();

        public override int Order => 13;
        public override string ImplementationName => "Translation";

        [FieldDefinition(1, Label = "CustomFormatsSpecificationTranslation", Type = FieldType.Select, SelectOptions = typeof(ComicTranslation))]
        public int Value { get; set; } = (int)ComicTranslation.Fan;

        protected override bool IsSatisfiedByWithoutNegate(CustomFormatInput input)
        {
            var translation = input.TranslationType != TranslationType.Unknown
                ? input.TranslationType
                : input.ChapterInfo?.TranslationType ?? TranslationType.Unknown;

            return (ComicTranslation)Value == ComicTranslation.Fan
                ? translation == TranslationType.Fan
                : translation == TranslationType.Machine;
        }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
