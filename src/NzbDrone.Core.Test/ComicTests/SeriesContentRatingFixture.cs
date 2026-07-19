using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ComicTests
{
    [TestFixture]
    public class SeriesContentRatingFixture : CoreTest
    {
        [TestCase("SAFE", null)]
        [TestCase("SUGGESTIVE", "MA15+")]
        [TestCase("erotica", "Mature 17+")]
        [TestCase("PORNOGRAPHIC", "Adults Only 18+")]
        [TestCase(null, null)]
        public void should_map_to_comic_info_age_rating(string contentRating, string expected)
        {
            SeriesContentRating.ToComicInfoAgeRating(contentRating).Should().Be(expected);
        }

        [TestCase("SAFE", null)]
        [TestCase("SUGGESTIVE", "15+")]
        [TestCase("EROTICA", "17+")]
        [TestCase("pornographic", "Adult")]
        [TestCase("", null)]
        public void should_map_to_mylar_age_rating(string contentRating, string expected)
        {
            SeriesContentRating.ToMylarAgeRating(contentRating).Should().Be(expected);
        }
    }
}
