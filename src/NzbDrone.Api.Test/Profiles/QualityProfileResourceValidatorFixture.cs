using FluentValidation.TestHelper;
using NUnit.Framework;
using Ocularr.Api.V1.Profiles.Quality;

namespace NzbDrone.Api.Test.Profiles
{
    [TestFixture]
    public class QualityProfileResourceValidatorFixture
    {
        private readonly QualityProfileQualityItemResourceValidator _validator = new();

        [TestCase(0.001)]
        [TestCase(150)]
        public void should_accept_max_size_up_to_150(double maxSize)
        {
            var resource = new QualityProfileQualityItemResource { MinSize = 0, PreferredSize = null, MaxSize = maxSize };

            _validator.TestValidate(resource).ShouldNotHaveAnyValidationErrors();
        }

        [Test]
        public void should_reject_max_size_above_150()
        {
            var resource = new QualityProfileQualityItemResource { MinSize = 0, PreferredSize = null, MaxSize = 150.001 };

            _validator.TestValidate(resource).ShouldHaveValidationErrorFor(r => r.MaxSize).WithErrorCode("LessThanOrEqualTo");
        }

        [Test]
        public void should_reject_preferred_size_above_150_without_max()
        {
            var resource = new QualityProfileQualityItemResource { MinSize = 0, PreferredSize = 150.001, MaxSize = null };

            _validator.TestValidate(resource).ShouldHaveValidationErrorFor(r => r.PreferredSize).WithErrorCode("LessThanOrEqualTo");
        }
    }
}
