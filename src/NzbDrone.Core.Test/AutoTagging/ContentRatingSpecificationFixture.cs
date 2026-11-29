using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.AutoTagging.Specifications;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;

namespace NzbDrone.Core.Test.AutoTagging
{
    [TestFixture]
    public class ContentRatingSpecificationFixture
    {
        [TestCase(ContentRatingLevel.Safe, "safe")]
        [TestCase(ContentRatingLevel.Suggestive, "suggestive")]
        [TestCase(ContentRatingLevel.Erotica, "erotica")]
        [TestCase(ContentRatingLevel.Pornographic, "pornographic")]
        public void should_match_rating(ContentRatingLevel level, string rating)
        {
            var subject = new ContentRatingSpecification { ContentRating = (int)level };

            subject.IsSatisfiedBy(new Series { ContentRating = rating }).Should().BeTrue();
        }

        [Test]
        public void should_not_match_other_rating()
        {
            var subject = new ContentRatingSpecification { ContentRating = (int)ContentRatingLevel.Pornographic };

            subject.IsSatisfiedBy(new Series { ContentRating = "safe" }).Should().BeFalse();
        }

        [Test]
        public void should_not_match_series_without_rating()
        {
            var subject = new ContentRatingSpecification { ContentRating = (int)ContentRatingLevel.Safe };

            subject.IsSatisfiedBy(new Series { ContentRating = null }).Should().BeFalse();
        }

        [Test]
        public void should_reject_unknown_rating()
        {
            new ContentRatingSpecification { ContentRating = 9 }.Validate().IsValid.Should().BeFalse();
        }
    }
}
