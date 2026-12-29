using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class BracketVolumeChapterParserFixture : CoreTest
    {
        [TestCase("Series Title c001 (v03)", 3, new[] { 1.0 })]
        [TestCase("Series Title c024-032 (v04)", 4, new[] { 24.0, 25, 26, 27, 28, 29, 30, 31, 32 })]
        [TestCase("Series Title c001-005x1 (v01)", 1, new[] { 1.0, 2, 3, 4, 5 })]
        [TestCase("Series Title - c001-006x1 (v01) [Group]", 1, new[] { 1.0, 2, 3, 4, 5, 6 })]
        [TestCase("Series Title v01 (c001-006)", 1, new[] { 1.0, 2, 3, 4, 5, 6 })]
        public void should_read_volume_next_to_bracketed_chapters(string title, int volume, double[] chapters)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.SeriesTitle.Should().Be("Series Title");
            result.VolumeNumbers.Should().Equal(volume);
            result.ChapterNumbers.Should().Equal(chapters.Select(c => (decimal)c));
            result.AbsoluteChapterNumbers.Should().BeEmpty();
        }

        [Test]
        public void should_read_chapter_range_with_repeated_marker()
        {
            var result = Parser.Parser.ParseTitle("Series Title c001-c010");

            result.SeriesTitle.Should().Be("Series Title");
            result.VolumeNumbers.Should().Equal(0);
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().Equal(1, 2, 3, 4, 5, 6, 7, 8, 9, 10);
        }

        [Test]
        public void should_read_decimal_chapter_at_range_end()
        {
            var result = Parser.Parser.ParseTitle("Series Title - c001-097.5 [Group]");

            result.SeriesTitle.Should().Be("Series Title");
            result.AbsoluteChapterNumbers.Should().Equal(Enumerable.Range(1, 97).Select(c => (decimal)c).Append(97.5m));
        }
    }
}
