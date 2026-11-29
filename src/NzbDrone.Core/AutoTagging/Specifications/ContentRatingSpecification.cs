using System;
using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.AutoTagging.Specifications
{
    public class ContentRatingSpecificationValidator : AbstractValidator<ContentRatingSpecification>
    {
        public ContentRatingSpecificationValidator()
        {
            RuleFor(c => (ContentRatingLevel)c.ContentRating).IsInEnum();
        }
    }

    public class ContentRatingSpecification : AutoTaggingSpecificationBase
    {
        private static readonly ContentRatingSpecificationValidator Validator = new();

        public override int Order => 1;
        public override string ImplementationName => "Content Rating";

        [FieldDefinition(1, Label = "AutoTaggingSpecificationContentRating", Type = FieldType.Select, SelectOptions = typeof(ContentRatingLevel))]
        public int ContentRating { get; set; }

        protected override bool IsSatisfiedByWithoutNegate(Series series)
        {
            return string.Equals(series.ContentRating, ((ContentRatingLevel)ContentRating).ToString(), StringComparison.OrdinalIgnoreCase);
        }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
