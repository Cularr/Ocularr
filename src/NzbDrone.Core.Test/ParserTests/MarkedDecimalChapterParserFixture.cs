using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class MarkedDecimalChapterParserFixture : CoreTest
    {
        [TestCase("Series Title v01.Ch.011.1 [SP]-Chapter Title", "Series Title", 1, 11.1)]
        [TestCase("Comic.Book v02 - Ch.25.2 [Extra]", "Comic Book", 2, 25.2)]
        [TestCase("Manga-Name_v03_Ch.42.3[Omake]", "Manga-Name", 3, 42.3)]
        [TestCase("Graphic_Novel.v04.Ch.5.4[SP]", "Graphic Novel", 4, 5.4)]
        [TestCase("Drama.Series v11 - Ch.7.1 [Extra]", "Drama Series", 11, 7.1)]
        public void should_parse_marked_decimal_chapter_as_special_not_chapter_part(string postTitle, string title, int volumeNumber, decimal chapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.VolumeNumbers.Should().Equal(volumeNumber);
            result.ChapterNumbers.Should().Equal(chapterNumber);
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.Special.Should().BeTrue();
            result.IsChapterPart.Should().BeFalse();
            result.IsDecimalChapterPart.Should().BeFalse();
            result.ChapterPart.Should().BeNull();
        }

        [TestCase("Series Title - Ch.10.1 [Extra].cbz", "Series Title", 10.1)]
        [TestCase("Series Title - c010.1 [Extra].cbz", "Series Title", 10.1)]
        [TestCase("Series Title - Ch.12.3 [Omake]", "Series Title", 12.3)]
        [TestCase("Series Title - Chapter 24.4 [SP]", "Series Title", 24.4)]
        [TestCase("Series Title - Ch.10.5 [Extra].cbz", "Series Title", 10.5)]
        [TestCase("Series Title - Ch.10.0 [SP].cbz", "Series Title", 10)]
        public void should_parse_marked_decimal_without_volume_as_special(string postTitle, string title, decimal number)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Concat(result.AbsoluteChapterNumbers).Should().Equal(number);
            result.Special.Should().BeTrue();
            result.IsChapterPart.Should().BeFalse();
            result.IsDecimalChapterPart.Should().BeFalse();
            result.ChapterPart.Should().BeNull();
        }

        [TestCase("SeriesTitle_v06 Ch.100.2[Omake]", "SeriesTitle", 6, 100.2)]
        [TestCase("Horror_Tales v13-Ch.200.1[Extra]", "Horror Tales", 13, 200.1)]
        public void should_parse_high_marked_decimal_as_absolute_special(string postTitle, string title, int volumeNumber, decimal absoluteChapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.VolumeNumbers.Should().Equal(volumeNumber);
            result.AbsoluteChapterNumbers.Should().Equal(absoluteChapterNumber);
            result.ChapterNumbers.Should().BeEmpty();
            result.Special.Should().BeTrue();
            result.IsChapterPart.Should().BeFalse();
            result.ChapterPart.Should().BeNull();
        }

        [Test]
        public void should_keep_numbered_special_chapter_part_with_marker()
        {
            var result = Parser.Parser.ParseTitle("Series Title - SP05.2 [Extra].cbz");

            result.Should().NotBeNull();
            result.NumberedSpecial.Should().BeTrue();
            result.ChapterNumbers.Should().Equal(5m);
            result.IsChapterPart.Should().BeTrue();
            result.ChapterPart.Should().Be(2);
        }

        [TestCase("Comic.Book v02 - Ch.25.2", 25, 2)]
        [TestCase("Manga-Name_v03_Ch.42.3", 42, 3)]
        public void should_keep_unmarked_decimal_chapter_as_chapter_part(string postTitle, decimal chapterNumber, int chapterPart)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.ChapterNumbers.Should().Equal(chapterNumber);
            result.Special.Should().BeFalse();
            result.IsChapterPart.Should().BeTrue();
            result.IsDecimalChapterPart.Should().BeTrue();
            result.ChapterPart.Should().Be(chapterPart);
        }
    }
}
