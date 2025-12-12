using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.AutoTagging.Specifications
{
    public class OrderingSpecificationValidator : AbstractValidator<OrderingSpecification>
    {
        public OrderingSpecificationValidator()
        {
            RuleFor(c => (Order)c.Value).IsInEnum();
        }
    }

    public class OrderingSpecification : AutoTaggingSpecificationBase
    {
        private static readonly OrderingSpecificationValidator Validator = new OrderingSpecificationValidator();

        public override int Order => 2;
        public override string ImplementationName => "Series Type";

        [FieldDefinition(1, Label = "AutoTaggingSpecificationOrdering", Type = FieldType.Select, SelectOptions = typeof(Order))]
        public int Value { get; set; }

        protected override bool IsSatisfiedByWithoutNegate(Series series)
        {
            return (int)series.Ordering == Value;
        }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
