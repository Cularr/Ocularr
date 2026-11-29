using System.Collections.Generic;
using System.Linq;
using FluentValidation;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.AutoTagging.Specifications
{
    public class CreatorSpecificationValidator : AbstractValidator<CreatorSpecification>
    {
        public CreatorSpecificationValidator()
        {
            RuleFor(c => c.Value).NotEmpty();
        }
    }

    public class CreatorSpecification : AutoTaggingSpecificationBase
    {
        private static readonly CreatorSpecificationValidator Validator = new();

        public override int Order => 1;
        public override string ImplementationName => "Creator";

        [FieldDefinition(1, Label = "AutoTaggingSpecificationCreator", Type = FieldType.Tag)]
        public IEnumerable<string> Value { get; set; }

        protected override bool IsSatisfiedByWithoutNegate(Series series)
        {
            return series.Creators.Any(creator => Value.ContainsIgnoreCase(creator.Name) || Value.ContainsIgnoreCase(creator.OriginalName));
        }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
