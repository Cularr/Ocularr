using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.AutoTagging.Specifications;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Test.AutoTagging
{
    [TestFixture]
    public class CreatorSpecificationFixture
    {
        private static Series GivenSeries(params Creator[] creators)
        {
            return new Series { Creators = new List<Creator>(creators) };
        }

        [TestCase("Junji Ito")]
        [TestCase("junji ito")]
        [TestCase("伊藤潤二")]
        public void should_match_creator_by_name_or_original_name(string value)
        {
            var subject = new CreatorSpecification { Value = new[] { value } };

            subject.IsSatisfiedBy(GivenSeries(new Creator { Name = "Junji Ito", OriginalName = "伊藤潤二", Roles = new List<CreatorRole> { CreatorRole.StoryAndArt } })).Should().BeTrue();
        }

        [Test]
        public void should_not_match_other_creator()
        {
            var subject = new CreatorSpecification { Value = new[] { "Naoki Urasawa" } };

            subject.IsSatisfiedBy(GivenSeries(new Creator { Name = "Junji Ito" })).Should().BeFalse();
        }

        [Test]
        public void should_not_match_series_without_creators()
        {
            var subject = new CreatorSpecification { Value = new[] { "Junji Ito" } };

            subject.IsSatisfiedBy(GivenSeries()).Should().BeFalse();
        }

        [Test]
        public void should_reverse_match_when_negated()
        {
            var subject = new CreatorSpecification { Value = new[] { "Junji Ito" }, Negate = true };

            subject.IsSatisfiedBy(GivenSeries(new Creator { Name = "Junji Ito" })).Should().BeFalse();
        }

        [Test]
        public void should_require_value()
        {
            new CreatorSpecification { Value = new List<string>() }.Validate().IsValid.Should().BeFalse();
        }
    }
}
