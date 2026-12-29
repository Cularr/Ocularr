using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class PathParserFixture : CoreTest
    {
        [TestCase(@"z:\manga\Series Title (2003)\Volume 3\v03.Ch.005 - Title.cbz", 3, 5)]
        [TestCase(@"z:\manga\Series Title\Volume 16\v16.Ch.003 - The Title.cbz", 16, 3)]
        [TestCase(@"z:\manga\Series Title\Specials\v00.Ch.016 - Dear Title - Scan SD.cbz", 0, 16)]
        [TestCase(@"D:\shares\Series\Series Title\Volume 2\v02.Ch.021 - 94 Title - Retail HD.cbz", 2, 21)]
        [TestCase(@"D:\shares\Series\Series (2003)\Volume 2\v02.Ch.021.cbz", 2, 21)]
        [TestCase(@"C:/Test/Series/Series.4x05.Scan.SD-LOL.cbz", 4, 5)]
        [TestCase(@"P:\Series\Series Title\Volume 6\v06.Ch.013 - 5 to 9 - Retail HD.cbz", 6, 13)]
        [TestCase(@"S:\Series Drop\Series - 10x11 - Title [Scan SD]\1011 - Title.cbz", 10, 11)]
        [TestCase(@"/Series Drop/Series - 10x11 - Title [Scan SD]/1011 - Title.cbz", 10, 11)]
        [TestCase(@"S:\Series Drop\Series Title - 10x12 - 24 Hours of Reading [Scan SD]\1012 - Hours of Reading.cbz", 10, 12)]
        [TestCase(@"/Series Drop/Series Title - 10x12 - 24 Hours of Reading [Scan SD]/1012 - Hours of Reading.cbz", 10, 12)]
        [TestCase(@"S:\Series Drop\Series Title - 10x12 - 24 Hours of Reading [Scan SD]\Hours of Reading.cbz", 10, 12)]
        [TestCase(@"/Series Drop/Series Title - 10x12 - 24 Hours of Reading [Scan SD]/Hours of Reading.cbz", 10, 12)]
        [TestCase(@"E:\Downloads\manga\Series.Title.v01.Ch.001.Scan.HD\ajifajjjeaeaeqwer_eppj.cbz", 1, 1)]
        [TestCase(@"C:\Test\Unsorted\Series.Title.v01.Ch.001.Scan.HD\tbbt101.cbz", 1, 1)]
        [TestCase(@"C:\Test\Unsorted\Series.Title.v02.Ch.019.Retail.HD-SiNNERS-RP\ba27283b17c00d01193eacc02a8ba98eeb523a76.cbz", 2, 19)]
        [TestCase(@"C:\Test\Unsorted\Series.Title.v02.Ch.018.Retail.HD-SiNNERS-RP\45a55debe3856da318cc35882ad07e43cd32fd15.cbz", 2, 18)]
        [TestCase(@"C:\Test\Series\Volume 01\01 Prologue (Retail FHD).cbz", 1, 1)]
        [TestCase(@"C:\Test\Series\Volume 01\1 Prologue (Retail FHD).cbz", 1, 1)]
        [TestCase(@"C:\Test\Series\Volume 1\02 Honor Thy Father (Retail FHD).cbz", 1, 2)]
        [TestCase(@"C:\Test\Series\Volume 1\2 Honor Thy Developer (Retail FHD).cbz", 1, 2)]
        [TestCase(@"C:\Test\Series\Volume 2 - Total Series Action\01. Total Series Action - Chapter 1 - Monster Cash.cbz", 2, 1)]
        [TestCase(@"C:\Test\Series\Volume 2\01. Total Series Action - Chapter 1 - Monster Cash.cbz", 2, 1)]
        [TestCase(@"C:\Test\Series\Volume 1\02.04.24 - v01.Ch.001 - The Rabbit Hole.cbz", 1, 1)]
        [TestCase(@"C:\Test\Series\Volume 1\8 Series Rules - v01.Ch.001 - Prologue.cbz", 1, 1)]
        [TestCase(@"C:\Test\Series Title\Series Title v02.Ch.001.cbz", 2, 1)]
        [TestCase(@"C:\Test\Series Title\Series Title v2.Ch.1.cbz", 2, 1)]
        [TestCase(@"C:\Test\Series Title\Series Title v2.Ch.10.cbz", 2, 10)]
        [TestCase(@"C:\Test\Series Title\v02.Ch.001.cbz", 2, 1)]
        [TestCase(@"C:\Test\Series Title\Series Title v02.Ch.010.cbz", 2, 10)]
        [TestCase(@"C:\Test\Series Title v01.Ch.002\Series Title v02.Ch.001 ScanFHD Digital.cbz", 2, 1)]
        [TestCase(@"C:\Manga\Series\Vol.1 Chapter 2\1.cbz", 1, 2)]
        [TestCase(@"C:\Manga\Series\Vol.01 Ch.002\01.cbz", 1, 2)]
        [TestCase(@"C:\Manga\Series\Vol 3 Ch 15\2.cbz", 3, 15)]
        [TestCase(@"C:\Manga\Series\Vol.1 Chapter 2\page.cbz", 1, 2)]
        [TestCase(@"C:\Manga\Series\Vol.1 Chapter 2\v03c04.cbz", 3, 4)]
        [TestCase(@"C:\Manga\Series\Vol.1 Ch.2 - Title\001.jpg", 1, 2)]
        [TestCase(@"C:\Test\Series\Series Title V02 01.cbz", 2, 1)]
        [TestCase(@"C:\Test\시리즈 제목\2권\015화.cbz", 2, 15)]
        [TestCase(@"C:\Test\시리즈 제목\02권\015화.cbz", 2, 15)]
        [TestCase(@"C:\Test\시리즈 제목\제2권\015화.cbz", 2, 15)]
        [TestCase(@"C:\Test\시리즈 제목\제 2 권\제15회.cbz", 2, 15)]
        [TestCase(@"C:\Test\시리즈 제목\2권\시리즈 제목 015화.cbz", 2, 15)]
        [TestCase(@"C:\Test\시리즈 제목\2권\015.cbz", 2, 15)]
        public void should_parse_from_path(string path, int volume, int chapter)
        {
            var result = Parser.Parser.ParsePath(path.AsOsAgnostic());

            result.ChapterNumbers.Should().HaveCount(1);
            result.VolumeNumbers.Should().Equal(volume);
            result.ChapterNumbers[0].Should().Be(chapter);
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();

            ExceptionVerification.IgnoreWarns();
        }

        [TestCase("#001.English.cbz")]
        [TestCase("#001.Indonesian.cbz")]
        public void should_reject_titleless_issue_file_with_language(string fileName)
        {
            Parser.Parser.ParseTitle(fileName).Should().BeNull();
        }

        [TestCase("/comics/Series Title (2011)/#001.English.cbz", "English")]
        [TestCase("/comics/Series Title (2011)/#001.Indonesian.cbz", "Unknown")]
        public void should_use_series_folder_for_titleless_issue_with_language(string path, string language)
        {
            var result = Parser.Parser.ParsePath(path.AsOsAgnostic());

            result.SeriesTitle.Should().Be("Series Title (2011)");
            result.SeriesTitleInfo.TitleWithoutYear.Should().Be("Series Title");
            result.SeriesTitleInfo.Year.Should().Be(2011);
            result.AbsoluteChapterNumbers.Should().Equal(1m);
            result.Languages.Should().Equal((Language)language);
        }

        [TestCase(@"C:\Manga\Series Title [es]\012.cbz")]
        [TestCase(@"C:\Manga\Series Title [es]\012 - Chapter Title.cbz")]
        public void should_parse_language_tag_from_series_folder(string path)
        {
            var result = Parser.Parser.ParsePath(path.AsOsAgnostic());

            result.SeriesTitle.Should().Be("Series Title");
            result.Languages.Should().Equal(Language.Spanish);
            result.AbsoluteChapterNumbers.Should().Equal(12);

            ExceptionVerification.IgnoreWarns();
        }

        [TestCase("2권", 2)]
        [TestCase("제02권", 2)]
        [TestCase("권 2", 2)]
        public void should_parse_korean_volume_folder(string folderName, int volume)
        {
            Parser.Parser.ParseVolumeFolder(folderName).Should().Be(volume);
        }

        [TestCase(@"01-03\The Series Title (2010) - 1x01-02-03 - Chapter Title Scan-HD Proper", "The Series Title (2010)", 1, new[] { 1, 2, 3 })]
        [TestCase(@"Volume 2\C05-06 - Chapter Title Retail-HD Proper", "", 2, new[] { 5, 6 })]
        public void should_parse_multi_chapter_from_path(string path, string title, int volume, int[] chapters)
        {
            var result = Parser.Parser.ParsePath(path.AsOsAgnostic());

            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Should().HaveCount(chapters.Length);
            result.VolumeNumbers.Should().Equal(volume);
            result.ChapterNumbers.Should().BeEquivalentTo(chapters);
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();

            ExceptionVerification.IgnoreWarns();
        }
    }
}
