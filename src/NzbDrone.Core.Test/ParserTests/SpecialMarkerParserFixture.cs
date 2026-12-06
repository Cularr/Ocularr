using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class SpecialMarkerParserFixture : CoreTest
    {
        [TestCase("Series Title - SP001", "Series Title", new double[] { 1 })]
        [TestCase("Series Title - SP001 Digital HQ.cbz", "Series Title", new double[] { 1 })]
        [TestCase("Series Title - SP05-06.cbz", "Series Title", new double[] { 5, 6 })]
        [TestCase("Series Title 100 - SP01 Digital HQ.cbz", "Series Title 100", new double[] { 1 })]
        public void should_parse_numbered_special(string title, string series, double[] chapters)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(series);
            result.VolumeNumbers.Should().Equal(0);
            result.ChapterNumbers.Should().Equal(System.Array.ConvertAll(chapters, c => (decimal)c));
            result.Special.Should().BeTrue();
        }

        [TestCase("Series Title - SP05.2 - Bonus")]
        [TestCase("Series Title - SP05-SP06 - Bonus")]
        [TestCase("Series Title - SP00.2 - Bonus")]
        [TestCase("Series Title - SP100.2 - Bonus")]
        public void should_not_fall_back_to_title_matching_for_numbered_special(string title)
        {
            Parser.Parser.ParseTitle(title).IsPossibleSpecialChapter.Should().BeFalse();
        }

        [TestCase("Series Title - SP120 Digital HQ.cbz", 120)]
        [TestCase("Series Title - SP100.2 - Bonus", 100)]
        public void should_keep_high_special_numbers_as_chapters(string title, int chapter)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.VolumeNumbers.Should().Equal(0);
            result.ChapterNumbers.Should().Equal((decimal)chapter);
            result.AbsoluteChapterNumbers.Should().BeEmpty();
        }

        [TestCase("Series Title SP05 (Digital) [Group].cbz")]
        [TestCase("Series Title - SP1.MU - Bonus.cbz")]
        [TestCase("Series_Title_SP12.cbz")]
        public void should_not_parse_special_marker_without_dash_separator(string title)
        {
            Parser.Parser.ParseTitle(title).Should().BeNull();
        }

        [TestCase("SERIES x TITLE v01 (Digital)", "SERIES x TITLE")]
        [TestCase("example.com - SERIES4TITLE V01C01.cbz", "SERIES4TITLE")]
        [TestCase("Series Title v02 (Digital)", "Series Title")]
        public void should_not_take_words_starting_with_sp_as_special(string title, string series)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.SeriesTitle.Should().Be(series);
            result.Special.Should().BeFalse();
        }
    }
}
