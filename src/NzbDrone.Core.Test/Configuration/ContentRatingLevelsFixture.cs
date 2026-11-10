using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Configuration;

namespace NzbDrone.Core.Test.Configuration
{
    [TestFixture]
    public class ContentRatingLevelsFixture
    {
        [TestCase(ContentRatingLevel.Safe, new[] { "safe" })]
        [TestCase(ContentRatingLevel.Suggestive, new[] { "safe", "suggestive" })]
        [TestCase(ContentRatingLevel.Erotica, new[] { "safe", "suggestive", "erotica" })]
        public void should_list_ratings_up_to_level(ContentRatingLevel level, string[] expected)
        {
            ContentRatingLevels.UpTo(level).Should().Equal(expected);
        }

        [Test]
        public void should_not_filter_pornographic()
        {
            ContentRatingLevels.UpTo(ContentRatingLevel.Pornographic).Should().BeNull();
        }
    }
}
