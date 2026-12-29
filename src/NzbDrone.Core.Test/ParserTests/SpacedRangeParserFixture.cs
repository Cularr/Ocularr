using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class SpacedRangeParserFixture : CoreTest
    {
        [TestCase("Series Title [Vol.1 - Vol.18][Group][CBZ]", 1, 18)]
        [TestCase("Series Title v098-v102", 98, 102)]
        [TestCase("[Group] Series Title Vol. 1 - 41 (Digital)", 1, 41)]
        [TestCase("Series Title TPB 01-03", 1, 3)]
        public void should_read_volume_range(string title, int first, int last)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.SeriesTitle.Should().Be("Series Title");
            result.VolumeNumbers.Should().Equal(Enumerable.Range(first, last - first + 1));
            result.AbsoluteChapterNumbers.Should().BeEmpty();
        }

        [Test]
        public void should_keep_language_tag_before_volume_range()
        {
            var result = Parser.Parser.ParseTitle("Series Title [Manga Ita Cbr] vol. 01-37");

            result.SeriesTitle.Should().Be("Series Title");
            result.VolumeNumbers.Should().Equal(Enumerable.Range(1, 37));
            result.Languages.Should().Equal(Language.Italian);
        }

        [Test]
        public void should_read_chapter_range_before_pack_word()
        {
            var result = Parser.Parser.ParseTitle("Series Title Chapters 012-018 Pack");

            result.SeriesTitle.Should().Be("Series Title");
            result.AbsoluteChapterNumbers.Should().Equal(12, 13, 14, 15, 16, 17, 18);
        }
    }
}
