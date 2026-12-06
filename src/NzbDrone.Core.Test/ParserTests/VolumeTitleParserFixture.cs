using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests;

[TestFixture]
public class VolumeTitleParserFixture : CoreTest
{
    [TestCase("[Group] Series Title Curse (BS11 1280x720 x264 AAC)", "Series Title Curse")]
    [TestCase("[Group] Series Title Curse (BDRip 1920x1080 x264 FLAC) [ABCD1234]", "Series Title Curse")]
    [TestCase("[Group] Series.Title - Curse (BD, 720p)", "Series.Title - Curse")]
    [TestCase("Series Title Curse [Bluray.1080p.HEVC.AAC.ITA.FLAC.JAP.Sub.Ita]", "Series Title Curse")]
    [TestCase("[Group] Series Title: Curse [Dual Audio 10bit 1080p][HEVC-x265]", "Series Title: Curse")]
    public void should_return_the_title_when_there_is_no_volume_or_chapter(string releaseTitle, string expectedTitle)
    {
        var result = Parser.Parser.ParseVolumeTitle(releaseTitle);

        result.Should().NotBeNull();
        result.SeriesTitle.Should().Be(expectedTitle);
        result.FullVolume.Should().BeTrue();
        result.IsVolumeTitle.Should().BeTrue();
        result.VolumeNumbers.Should().BeEmpty();
        result.ChapterNumbers.Should().BeEmpty();
        result.AbsoluteChapterNumbers.Should().BeEmpty();
    }

    [TestCase("Series Title (Deluxe Edition) (Digital)")]
    [TestCase("Series Title Deluxe Edition (Digital)")]
    public void should_flag_collected_edition_of_volume_title(string releaseTitle)
    {
        Parser.Parser.ParseVolumeTitle(releaseTitle).CollectedEdition.Should().BeTrue();
    }

    [TestCase("Series Title (Full Color)", "Series Title")]
    [TestCase("Series Title Full Color", "Series Title")]
    public void should_strip_colored_edition_from_volume_title(string releaseTitle, string expectedTitle)
    {
        var result = Parser.Parser.ParseVolumeTitle(releaseTitle);

        result.SeriesTitle.Should().Be(expectedTitle);
        result.ColoredEdition.Should().BeTrue();
    }

    [TestCase("[Group] Series Title Curse (BD 1280x720 x264 AAC)")]
    [TestCase("[Group] Series Title: Curse [Dual Audio 10bit 1080p][HEVC-x265]")]
    public void should_populate_the_fields_the_decision_engine_reads(string releaseTitle)
    {
        var result = Parser.Parser.ParseVolumeTitle(releaseTitle);

        result.Quality.Should().NotBeNull();
        result.Quality.Quality.Should().NotBeNull();
        result.Languages.Should().NotBeNullOrEmpty();
    }

    [TestCase("[Group][Series Title: Curse][BDRip][1080P_x265(10bit)-FLAC][ALL]")]
    [TestCase("[Group][Series Title Curse][1080p][x264]")]
    [TestCase("[Group] Series Title Curse () (1080p)")]
    public void should_not_return_a_title_when_stripping_leaves_metadata(string releaseTitle)
    {
        Parser.Parser.ParseVolumeTitle(releaseTitle).Should().BeNull();
    }

    [TestCase("[Group] Series Title Curse (OVA)")]
    [TestCase("[Group] Series Title Curse [OVA]")]
    [TestCase("[Group] Series Title Curse (Special)")]
    [TestCase("[Group] Series Title Curse (NCOP)")]
    [TestCase("[Group] Series Title Curse (NCED)")]
    [TestCase("[Group] Series Title Curse SP01")]
    [TestCase("[Group] Series Title Curse {SP01v2}")]
    public void should_not_return_a_title_for_an_extra(string releaseTitle)
    {
        Parser.Parser.ParseVolumeTitle(releaseTitle).Should().BeNull();
    }

    [TestCase("Series Title V02C05 ScanHQ Digital")]
    [TestCase("[Group] Series Title - 05 (1080p)")]
    [TestCase("Series Title V02 ScanHQ Digital")]
    public void should_not_flag_a_release_the_regexes_can_parse(string releaseTitle)
    {
        Parser.Parser.ParseTitle(releaseTitle).IsVolumeTitle.Should().BeFalse();
    }

    [TestCase("THIS SHOULD NEVER PARSE")]
    [TestCase("Vrq6e1Aba3U amCjuEgV5R2QvdsLEGYF3YQAQkw8")]
    [TestCase("[Group] Series Title Curse (BS11 1280x720 x264 AAC)")]
    public void should_leave_parse_title_rejecting_what_it_rejects_today(string releaseTitle)
    {
        Parser.Parser.ParseTitle(releaseTitle).Should().BeNull();
    }
}
