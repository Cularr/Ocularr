using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class WebtoonParserFixture : CoreTest
    {
        [TestCase("[lord_ne] Return of the Blossoming Blade (Return of the Mount Hua Sect) ch001-158 (Complete) [WEBTOON]", true)]
        [TestCase("[Dalte] Coffin Jackson (2015) (Digital) (LINE Webtoon)", true)]
        [TestCase("Webtoon Character Na Kang Lim c001", true)]
        [TestCase("Return_of_the_Blossoming_Blade_c001_[WEBTOON].cbz", true)]
        [TestCase("Solo Leveling {2021-2023} {Digital} {Tapas} {4str0}", true)]
        [TestCase("A Returner's Magic Should Be Special {2021-2024} {Digital} {4str0}", true)]
        [TestCase("4 Cut Hero {2015-2024} {Digital} {Cobalt + lord_ne + 4str0} [Completed]", true)]
        [TestCase("Mob Psycho 100 {SP01}.cbz", false)]
        [TestCase("Series Title (2010) {01} Chapter Title (1).Scan-HD", false)]
        [TestCase("Eagle 459 {1991-01-05].cbz", false)]
        [TestCase("Chainsaw Man v09 (Digital)", false)]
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
            Parser.Parser.ParseTitle("[GM-Team][国漫][Sequential Title][WEBTOON][2019][234][Scan]").Webtoon.Should().BeTrue();
        }

        [Test]
        public void should_set_webtoon_without_changing_series_title()
        {
            var result = Parser.Parser.ParseTitle("Webtoon Character Na Kang Lim c001");

            result.Webtoon.Should().BeTrue();
            result.SeriesTitle.Should().Be("Webtoon Character Na Kang Lim");
        }

        [TestCase("Solo Leveling Webtoon c001")]
        [TestCase("Solo Leveling (Webtoon) v01c01")]
        [TestCase("Solo Leveling [WEBTOON] c001")]
        [TestCase("Solo_Leveling_Webtoon_c001.cbz")]
        [TestCase("Solo Leveling Fan TL Webtoon c001")]
        public void should_remove_webtoon_marker_from_series_name(string title)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.Webtoon.Should().BeTrue();
            result.SeriesTitle.Should().Be("Solo Leveling");
        }

        [TestCase("Look Back (Webtoon)")]
        [TestCase("Look Back Webtoon")]
        public void should_remove_webtoon_marker_from_volume_title(string title)
        {
            var result = Parser.Parser.ParseVolumeTitle(title);

            result.Webtoon.Should().BeTrue();
            result.SeriesTitle.Should().Be("Look Back");
        }
    }
}
