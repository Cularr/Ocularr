using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class WebtoonParserFixture : CoreTest
    {
        [TestCase("[lord_ne] Series Title (Alternate Title) ch001-158 (Complete) [WEBTOON]", true)]
        [TestCase("[Dalte] Series Title (2015) (Digital) (LINE Webtoon)", true)]
        [TestCase("Webtoon Series Title c001", true)]
        [TestCase("Series_Title_c001_[WEBTOON].cbz", true)]
        [TestCase("Series Title {2021-2023} {Digital} {Tapas} {4str0}", true)]
        [TestCase("A Series Title's Chapter Title Be Special {2021-2024} {Digital} {4str0}", true)]
        [TestCase("4 Series Title {2015-2024} {Digital} {Cobalt + lord_ne + 4str0} [Completed]", true)]
        [TestCase("Series Title 100 {SP01}.cbz", false)]
        [TestCase("Series Title (2010) {01} Chapter Title (1).Scan-HD", false)]
        [TestCase("Series Title 459 {1991-01-05].cbz", false)]
        [TestCase("Series Title v09 (Digital)", false)]
        [TestCase("Webtoons Unlimited v01", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void should_detect_webtoon(string title, bool expected)
        {
            WebtoonParser.IsWebtoon(title).Should().Be(expected);
        }

        [Test]
        public void should_detect_marker_dropped_by_title_cleanup()
        {
            Parser.Parser.ParseTitle("[GM-Team][国漫][Series Title][WEBTOON][2019][234][Scan]").Webtoon.Should().BeTrue();
        }

        [Test]
        public void should_set_webtoon_without_changing_series_title()
        {
            var result = Parser.Parser.ParseTitle("Webtoon Series Title c001");

            result.Webtoon.Should().BeTrue();
            result.SeriesTitle.Should().Be("Webtoon Series Title");
        }

        [TestCase("Series Title Webtoon c001")]
        [TestCase("Series Title (Webtoon) v01c01")]
        [TestCase("Series Title [WEBTOON] c001")]
        [TestCase("Series_Title_Webtoon_c001.cbz")]
        [TestCase("Series Title Fan TL Webtoon c001")]
        public void should_remove_webtoon_marker_from_series_name(string title)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.Webtoon.Should().BeTrue();
            result.SeriesTitle.Should().Be("Series Title");
        }

        [TestCase("Series Title (Webtoon)")]
        [TestCase("Series Title Webtoon")]
        public void should_remove_webtoon_marker_from_volume_title(string title)
        {
            var result = Parser.Parser.ParseVolumeTitle(title);

            result.Webtoon.Should().BeTrue();
            result.SeriesTitle.Should().Be("Series Title");
        }
    }
}
