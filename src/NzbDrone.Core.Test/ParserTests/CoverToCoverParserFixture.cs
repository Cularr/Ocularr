using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class CoverToCoverParserFixture : CoreTest
    {
        [TestCase("Series Title v01-10 (c2c) (KickTheKitty + XRA-Empire + Trite)", true)]
        [TestCase("Series Title! v01-09 (2021-2026) (c2c) (Trite)", true)]
        [TestCase("Series Title Golden v01-25 (c2c) (phillywilly-Empire + Trite)", true)]
        [TestCase("Series Title - c083 (Digital) (c2c) [Group]", true)]
        [TestCase("Series.Title.V01C05.C2C.cbz", true)]
        [TestCase("Series_Title_v01_(c2c).cbz", true)]
        [TestCase("Series Title 509 36p ctc (12-1981) flattermann.cbr", true)]
        [TestCase("Series Title 001 (2020) (CtC) (Scan)", true)]
        [TestCase("Series Title v09 (Digital)", false)]
        [TestCase("Series Title - c083 [Group]", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void should_detect_cover_to_cover(string title, bool expected)
        {
            CoverToCoverParser.IsCoverToCover(title).Should().Be(expected);
        }

        [Test]
        public void should_detect_marker_dropped_by_title_cleanup()
        {
            Parser.Parser.ParseTitle("[GM-Team][国漫][Series Title][c2c][2019][234][Scan]").CoverToCover.Should().BeTrue();
        }

        [Test]
        public void should_set_cover_to_cover_when_parsing_title()
        {
            var result = Parser.Parser.ParseTitle("Series Title! v01 (2021) (c2c) (Trite)");

            result.CoverToCover.Should().BeTrue();
            result.SeriesTitle.Should().Be("Series Title!");
        }

        [TestCase("Series Title v01-v03 C2C (Digital)", new[] { 1, 2, 3 })]
        [TestCase("Series Title v01 C2C (Digital)", new[] { 1 })]
        [TestCase("Series.Title.v01.c2c.cbz", new[] { 1 })]
        [TestCase("Series Title v01-v03 (c2c) (Digital)", new[] { 1, 2, 3 })]
        public void should_not_parse_cover_to_cover_marker_as_chapter(string title, int[] volumes)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.CoverToCover.Should().BeTrue();
            result.SeriesTitle.Should().Be("Series Title");
            result.VolumeNumbers.Should().Equal(volumes);
            result.ChapterNumbers.Should().BeEmpty();
        }

        [Test]
        public void should_parse_issue_before_ctc_marker()
        {
            var result = Parser.Parser.ParseTitle("Series Title 509 36p ctc (12-1981) flattermann.cbr");

            result.CoverToCover.Should().BeTrue();
            result.SeriesTitle.Should().Be("Series Title");
            result.AbsoluteChapterNumbers.Should().Equal(509m);
        }

        [Test]
        public void should_keep_chapter_before_cover_to_cover_marker()
        {
            var result = Parser.Parser.ParseTitle("Series.Title.V01C05.C2C.cbz");

            result.CoverToCover.Should().BeTrue();
            result.VolumeNumbers.Should().Equal(1);
            result.ChapterNumbers.Should().Equal(5m);
        }

        [TestCase("Series Title c2c v01")]
        [TestCase("Series Title (c2c) v01")]
        [TestCase("Series_Title_C2C_v01.cbz")]
        [TestCase("Series Title Upscaled c2c v01")]
        [TestCase("Series Title ctc v01")]
        [TestCase("Series Title (CTC) v01")]
        public void should_remove_cover_to_cover_marker_from_series_name(string title)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.CoverToCover.Should().BeTrue();
            result.SeriesTitle.Should().Be("Series Title");
        }

        [TestCase("Series Title (c2c)")]
        [TestCase("Series Title c2c")]
        public void should_remove_cover_to_cover_marker_from_volume_title(string title)
        {
            var result = Parser.Parser.ParseVolumeTitle(title);

            result.CoverToCover.Should().BeTrue();
            result.SeriesTitle.Should().Be("Series Title");
        }
    }
}
