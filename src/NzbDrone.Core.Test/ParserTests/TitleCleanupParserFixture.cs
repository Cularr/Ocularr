using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class TitleCleanupParserFixture : CoreTest
    {
        [TestCase("Series Title (#012) (2016)", "Series Title", 12)]
        [TestCase("[Series Title] 001", "Series Title", 1)]
        [TestCase("Series Title 100 - 001 (Digital)", "Series Title 100", 1)]
        public void should_clean_title_before_issue(string title, string seriesTitle, decimal issue)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.SeriesTitle.Should().Be(seriesTitle);
            result.AbsoluteChapterNumbers.Should().Equal(issue);
        }

        [Test]
        public void should_drop_comma_before_volume_marker()
        {
            var result = Parser.Parser.ParseTitle("Series Title, Tome 1 - Story Title");

            result.SeriesTitle.Should().Be("Series Title");
            result.VolumeNumbers.Should().Equal(1);
        }
    }
}
