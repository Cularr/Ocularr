using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class NumberWordParserFixture : CoreTest
    {
        [TestCase("Series Title (Book 33) - Volume Title (2019) (digital) (Group)", 33)]
        [TestCase("Series Title Book 2 (2020)", 2)]
        [TestCase("Series Title Volumen 3", 3)]
        [TestCase("Series Title T12b", 12)]
        public void should_read_volume_word(string title, int volume)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.SeriesTitle.Should().Be("Series Title");
            result.VolumeNumbers.Should().Equal(volume);
            result.AbsoluteChapterNumbers.Should().BeEmpty();
        }

        [Test]
        public void should_read_int_as_collected_volume()
        {
            var result = Parser.Parser.ParseTitle("Series Title INT03");

            result.SeriesTitle.Should().Be("Series Title");
            result.VolumeNumbers.Should().Equal(3);
            result.CollectedEdition.Should().BeTrue();
        }

        [TestCase("Series Title Bölüm 12", 12)]
        [TestCase("Series Title - 3 - Issue Title (1967)", 3)]
        [TestCase("Series Title 2 - Issue Title (2003) (Group)", 2)]
        [TestCase("Series Title 005 [1995] Issue Title 1 of 8", 5)]
        [TestCase("Series Title Act 01 Chapter Name", 1)]
        [TestCase("Series Title Ch 12,5", 12.5)]
        [TestCase("Series Title - 7", 7)]
        public void should_read_chapter_word(string title, decimal chapter)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.SeriesTitle.Should().Be("Series Title");
            result.VolumeNumbers.Should().Equal(0);
            result.AbsoluteChapterNumbers.Should().Equal(chapter);
        }

        [TestCase("Series Title Final Act")]
        [TestCase("Series Title Ch 1,2,3")]
        [TestCase("Series Title 7")]
        public void should_not_parse_word_without_number(string title)
        {
            Parser.Parser.ParseTitle(title).Should().BeNull();
        }
    }
}
