using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class WebtoonSeasonParserFixture : CoreTest
    {
        [TestCase("Series Title Season 2 Ep. 74")]
        [TestCase("Series Title (S2) Episode 74")]
        public void should_keep_season_out_of_title(string title)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.SeriesTitle.Should().Be("Series Title");
            result.AbsoluteChapterNumbers.Should().Equal(74);
        }
    }
}
