using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class MiniSeriesChapterParserFixture : CoreTest
    {
        [TestCase("The.Big.Series.Leader.Part.2.ScanSD-SYS", "The Big Series Leader", 2)]
        [TestCase("kill-roy-was-here-e07-ScanHD", "kill-roy-was-here", 7)]
        [TestCase("Series and Show 2012 Part 1 REPACK ScanHD Scan-2HD", "Series and Show 2012", 1)]
        [TestCase("Series Show.2016.C04.Power.ScanHD.Digital-MARS", "Series Show 2016", 4)]

        // [TestCase("Killroy.Jumped.And.Was.Here.EP02.Chapter.Title.RetailSD-DEiTY", "Killroy.Jumped.And.Was.Here", 2)]
        // [TestCase("", "", 0)]
        public void should_parse_mini_series_chapter(string postTitle, string title, int chapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ChapterNumbers.Should().HaveCount(1);
            result.VolumeNumber.Should().Be(1);
            result.ChapterNumbers.First().Should().Be(chapterNumber);
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("It's a Series Title.C56.190121.ScanHD-NEXT.cbz", "It's a Series Title", 56, "2019-01-21")]
        [TestCase("My Only Series Title.C37.190120.ScanFHD-NEXT.cbz", "My Only Series Title", 37, "2019-01-20")]
        [TestCase("Series.Ch.191.190121.ScanHD-NEXT.cbz", "Series", 191, "2019-01-21")]
        [TestCase("The Series Title Challenge.C932.190120.ScanHD-NEXT.cbz", "The Series Title Challenge", 932, "2019-01-20")]
        [TestCase("백번의 추억.C12.251019.ScanFHD-F1RST", "백번의 추억", 12, "2025-01-19")]
        [TestCase("나는 SOLO <나는 솔로>.C223.251015.ScanFHD-F1RST", "나는 SOLO 나는 솔로", 223, "2025-10-15")]
        [TestCase("나는 SOLO 그 후, 사랑은 계속된다(나솔사계).E135.251016.ScanFHD-F1RST", "나는 SOLO 그 후, 사랑은 계속된다(나솔사계)", 135, "2025-10-16")]

        // [TestCase("", "", 0, "")]
        public void should_parse_korean_series_chapter(string postTitle, string title, int chapterNumber, string releasedate)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ChapterNumbers.Should().HaveCount(1);
            result.VolumeNumber.Should().Be(1);
            result.ChapterNumbers.First().Should().Be(chapterNumber);
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();

            // We don't support both SxxExx and releasedate yet
            // result.ReleaseDate.Should().Be(releasedate);
        }
    }
}
