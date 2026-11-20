using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class SpecialMarkerParserFixture : CoreTest
    {
        [TestCase("One Piece - SP001", "One Piece", new double[] { 1 })]
        [TestCase("One Piece - SP001 Digital HQ.cbz", "One Piece", new double[] { 1 })]
        [TestCase("Choujin X - SP05-06.cbz", "Choujin X", new double[] { 5, 6 })]
        [TestCase("Mob Psycho 100 - SP01 Digital HQ.cbz", "Mob Psycho 100", new double[] { 1 })]
        public void should_parse_numbered_special(string title, string series, double[] chapters)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(series);
            result.VolumeNumbers.Should().Equal(0);
            result.ChapterNumbers.Should().Equal(System.Array.ConvertAll(chapters, c => (decimal)c));
            result.Special.Should().BeTrue();
        }

        [TestCase("Choujin X - SP05.2 - Bonus")]
        [TestCase("Choujin X - SP05-SP06 - Bonus")]
        [TestCase("Choujin X - SP00.2 - Bonus")]
        [TestCase("Choujin X - SP100.2 - Bonus")]
        public void should_not_fall_back_to_title_matching_for_numbered_special(string title)
        {
            Parser.Parser.ParseTitle(title).IsPossibleSpecialChapter.Should().BeFalse();
        }

        [TestCase("Choujin X - SP120 Digital HQ.cbz", 120)]
        [TestCase("Choujin X - SP100.2 - Bonus", 100)]
        public void should_keep_high_special_numbers_as_chapters(string title, int chapter)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.VolumeNumbers.Should().Equal(0);
            result.ChapterNumbers.Should().Equal((decimal)chapter);
            result.AbsoluteChapterNumbers.Should().BeEmpty();
        }

        [TestCase("Choujin X SP05 (Digital) [Group].cbz")]
        [TestCase("Choujin X - SP1.MU - Bonus.cbz")]
        [TestCase("Choujin_X_SP12.cbz")]
        public void should_not_parse_special_marker_without_dash_separator(string title)
        {
            Parser.Parser.ParseTitle(title).Should().BeNull();
        }

        [TestCase("SPY x FAMILY v01 (Digital)", "SPY x FAMILY")]
        [TestCase("example.com - SP4RX V01C01.cbz", "SP4RX")]
        [TestCase("Spirits v02 (Digital)", "Spirits")]
        public void should_not_take_words_starting_with_sp_as_special(string title, string series)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.SeriesTitle.Should().Be(series);
            result.Special.Should().BeFalse();
        }
    }
}
