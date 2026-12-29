using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class TitleNumberParserFixture : CoreTest
    {
        [TestCase("Series Title (Publisher Name 2016) (2560)")]
        [TestCase("Series Title - Subtitle (Publisher) (GCT 2017)")]
        [TestCase("Series Title 2008 digital Group")]
        [TestCase("Series Title - Subtitle of the 1980s (2010) (digital-Group)")]
        public void should_not_take_year_or_decade_as_issue(string title)
        {
            Parser.Parser.ParseTitle(title).Should().BeNull();
        }

        [Test]
        public void should_take_bare_year_after_volume_as_year()
        {
            var result = Parser.Parser.ParseTitle("Series Title v02 2015");

            result.SeriesTitle.Should().Be("Series Title");
            result.VolumeNumbers.Should().Equal(2);
            result.AbsoluteChapterNumbers.Should().BeEmpty();
        }

        [Test]
        public void should_take_number_after_volume_and_dash_as_issue()
        {
            var result = Parser.Parser.ParseTitle("Series Title Vol. 3 - 050 (2018)");

            result.SeriesTitle.Should().Be("Series Title");
            result.AbsoluteChapterNumbers.Should().Equal(50);
        }

        [Test]
        public void should_not_take_bare_year_range_as_chapters()
        {
            Parser.Parser.ParseTitle("Series Title 2019-2021 (Digital)").Should().BeNull();
        }

        [Test]
        public void should_drop_leading_reading_order_index()
        {
            var result = Parser.Parser.ParseTitle("#06 - Series Title #1");

            result.SeriesTitle.Should().Be("Series Title");
            result.AbsoluteChapterNumbers.Should().Equal(1);
        }

        [Test]
        public void should_keep_bare_trailing_year_without_volume_an_issue()
        {
            var result = Parser.Parser.ParseTitle("Series Title 2020");

            result.SeriesTitle.Should().Be("Series Title");
            result.AbsoluteChapterNumbers.Should().Equal(2020);
        }
    }
}
