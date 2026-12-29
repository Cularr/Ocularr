using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class SequentialVersionFixture : CoreTest
    {
        [TestCase("Series Title - Ch.001 - (Digital) [Aquila]", 1)]
        [TestCase("Series Title - Ch.001v2 - (Digital) [Aquila]", 2)]
        [TestCase("Series Title - Ch.001 v2 - (Digital) [Aquila]", 2)]
        [TestCase("[SubsPlease] Series Title - Ch.001 (Digital) [B1F227CF]", 1)]
        [TestCase("[SubsPlease] Series Title - Ch.001v2 (Digital) [B1F227CF]", 2)]
        [TestCase("[SubsPlease] Series Title - Ch.001 v2 (Digital) [B1F227CF]", 2)]
        public void should_be_able_to_parse_repack(string title, int version)
        {
            var result = QualityParser.ParseQuality(title);
            result.Revision.Version.Should().Be(version);
        }

        [Test]
        public void should_take_version_after_chapter_name_as_revision()
        {
            var result = Parser.Parser.ParseTitle("Series Title - Chapter 01 Chapter Name v2");

            result.SeriesTitle.Should().Be("Series Title");
            result.VolumeNumbers.Should().Equal(0);
            result.AbsoluteChapterNumbers.Should().Equal(1);
            result.Quality.Revision.Version.Should().Be(2);
        }
    }
}
