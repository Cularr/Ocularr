using System.Collections.Generic;
using System.Linq;
using FluentValidation;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.AutoTagging.Specifications
{
    public class PublisherSpecificationValidator : AbstractValidator<PublisherSpecification>
    {
        public PublisherSpecificationValidator()
        {
            RuleFor(c => c.Value).NotEmpty();
        }
    }

    public class PublisherSpecification : AutoTaggingSpecificationBase
    {
        private static readonly PublisherSpecificationValidator Validator = new();

        public override int Order => 1;
        public override string ImplementationName => "Publisher";

        [FieldDefinition(1, Label = "AutoTaggingSpecificationPublisher", Type = FieldType.Tag)]
        public IEnumerable<string> Value { get; set; }

        protected override bool IsSatisfiedByWithoutNegate(Series series)
        {
            return Value.Any(value => series.GetPublisherNames().Any(publisher => publisher.EqualsIgnoreCase(value)));
        }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
