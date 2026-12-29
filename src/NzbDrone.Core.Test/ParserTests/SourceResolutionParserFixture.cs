using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class SourceResolutionParserFixture : CoreTest
    {
        [TestCase("Series Title T01 [Digital-1920] [Group]")]
        [TestCase("Series Title T01 [digital-1920] [Group]")]
        public void should_read_width_after_source_word(string title)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.VolumeNumbers.Should().Equal(1);
            result.Quality.Quality.Should().Be(Quality.DigitalHQ);
        }

        [Test]
        public void should_not_take_width_after_source_word_as_chapter()
        {
            Parser.Parser.ParseTitle("Series Title (2016) [Digital-1920] (Group)").Should().BeNull();
        }

        [Test]
        public void should_not_read_bare_bracketed_number_as_width()
        {
            var result = Parser.Parser.ParseTitle("Series Title T01 [1600]");

            result.VolumeNumbers.Should().Equal(1);
            result.Quality.Quality.Should().Be(Quality.Unknown);
        }
    }
}
