using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class MultiChapterParserFixture : CoreTest
    {
        [TestCase("Series.v03.Ch.001-006.DUAL.Scan.SD-danke-Empire", "Series", 3, new[] { 1, 2, 3, 4, 5, 6 })]
        [TestCase("Series.Title.v01.Ch.003-004.Scan.HD-DIMENSION", "Series Title", 1, new[] { 3, 4 })]
        [TestCase("Series.v03.Ch.001.v03.Ch.002.Scan.HD-DIMENSION", "Series", 3, new[] { 1, 2 })]
        [TestCase("The Series v01.Ch.001-002 Retail FHD", "The Series", 1, new[] { 1, 2 })]
        [TestCase("Series.Title.v02.Ch.004-005.Retail.FHD-BitBook", "Series Title", 2, new[] { 4, 5 })]
        [TestCase("Series.Title.v07.Ch.022-023.Scan.HD-DIMENSION", "Series Title", 7, new[] { 22, 23 })]
        [TestCase("Series Title - v07.Ch.022 - v07.Ch.023 - And Lots of Pages.. [Retail-HD].cbz", "Series Title", 7, new[] { 22, 23 })]
        [TestCase("v03.Ch.001-v03.Ch.002.Scan.HD-DIMENSION", "", 3, new[] { 1, 2 })]
        [TestCase("v02.Ch.004-005.Retail.FHD-BitBook", "", 2, new[] { 4, 5 })]
        [TestCase("v02.Ch.004-005.Retail.FHD-BitBook", "", 2, new[] { 4, 5 })]
        [TestCase("v02.Ch.003-004-005.Scan.SD-1r0n", "", 2, new[] { 3, 4, 5 })]
        [TestCase("Series Kings v02.Ch.009-010.Scan.HD-ASAP", "Series Kings", 2, new[] { 9, 10 })]
        [TestCase("Series Kings - v02.Ch.009-010 - Chapter Name [Scan SD] ", "Series Kings", 2, new[] { 9, 10 })]
        [TestCase("Hell on Series v02.Ch.009-010 Scan HD EVOLVE", "Hell on Series", 2, new[] { 9, 10 })]
        [TestCase("Hell.on.Series.v02.Ch.009-010.Scan.HD-EVOLVE", "Hell on Series", 2, new[] { 9, 10 })]
        [TestCase("Series's Title - v08.Ch.001-002 - Free Falling", "Series's Title", 8, new[] { 1, 2 })]
        [TestCase("v08.Ch.001-002 - Free Falling", "", 8, new[] { 1, 2 })]
        [TestCase("the.Series.v01.Ch.001-002.scan-lol", "the Series", 1, new[] { 1, 2 })]
        [TestCase("The Series US v01.Ch.001-002 Scan HD", "The Series US", 1, new[] { 1, 2 })]
        [TestCase("Series Title Volume 01 Chapter 05-06 Scan HD", "Series Title", 1, new[] { 5, 6 })]

        // [TestCase("My Name Is Series - v03.Ch.001-002 - My Name Is Code 28301-016 [Scan SD]", "My Name Is Series", 3, new[] { 1, 2 })]

        [TestCase("Series.v01.Ch.002-003.Retail.FHD-Rillant", "Series", 1, new[] { 2, 3 })]
        [TestCase("grp-manga-v01.Ch.011-012-Scan.HD", "grp-manga", 1, new[] { 11, 12 })]
        [TestCase("grp-manga-v01.Ch.011-012-scan.hd", "grp-manga", 1, new[] { 11, 12 })]
        [TestCase("Series Title.v06.Ch.001-Ch.002.Chapter Name.Retail.FHD", "Series Title", 6, new[] { 1, 2 })]
        [TestCase("Series Title.v06.Ch.001-002.Chapter Name.Retail.FHD", "Series Title", 6, new[] { 1, 2 })]
        [TestCase("Series Title.v06.Ch.001-v06.Ch.002.Chapter Name.Retail.FHD", "Series Title", 6, new[] { 1, 2 })]
        [TestCase("Series Title.v06.Ch.001-002.Chapter Name.Retail.FHD", "Series Title", 6, new[] { 1, 2 })]
        [TestCase("Series Title.v06.Ch.001-002-003.Chapter Name.Retail.FHD", "Series Title", 6, new[] { 1, 2, 3 })]
        [TestCase("Series Title.v06.Ch.001-003.Chapter Name.Retail.FHD", "Series Title", 6, new[] { 1, 2, 3 })]
        [TestCase("Series.Title.v05.Ch.001-002.Scan.HD", "Series Title", 5, new[] { 1, 2 })]
        [TestCase("Series.Title.v05.Ch.001-02.Scan.HD", "Series Title", 5, new[] { 1, 2 })]
        [TestCase("v01.Ch.001-003 - Chapter Title.Scan-HD", "", 1, new[] { 1, 2, 3 })]
        [TestCase("Series Title.v01.Ch.007-008.Retail.FHD-NEXT", "Series Title", 1, new[] { 7, 8 })]
        [TestCase("Series Title? v01.Ch.011-012 Retail FHD NEXT", "Series Title", 1, new[] { 11, 12 })]
        [TestCase("The Series Title (2010) - [v01.Ch.001-002-003] - Chapter Title", "The Series Title (2010)", 1, new[] { 1, 2, 3 })]
        [TestCase("[AqusiQ-TorrentS.pl]The.Name.of.the.Series.v01.Ch.005-006.Retail.FHD-Ralf[shogho]", "The Name of the Series", 1, new[] { 5, 6 })]
        [TestCase("[AgusiQ-TorrentS.pl] The.Name.of.the.Series.v01.Ch.005-006.Retail.FHD-Ralf [jans12]", "The Name of the Series", 1, new[] { 5, 6 })]
        [TestCase("The.Name.of.the.Series.v01.Ch.005-006.Retail.FHD-666", "The Name of the Series", 1, new[] { 5, 6 })]
        [TestCase("Series Title - v15.Ch.006-007 - City Chapter Scan-HD", "Series Title", 15, new[] { 6, 7 })]
        [TestCase("Series Title - v01.Ch.001-002-003 - Chapter Title Scan-HD", "Series Title", 1, new[] { 1, 2, 3 })]
        [TestCase("Series Title - [v02.Ch.001-002] - Chapter 1", "Series Title", 2, new[] { 1, 2 })]
        [TestCase("Series Title - [v02.Ch.001-002] - Chapter 1", "Series Title", 2, new[] { 1, 2 })]
        [TestCase("Series Title (2011) - v01.Ch.023-024 - ...E nuovi orizzonti [Scan HD].cbz", "Series Title (2011)", 1, new[] { 23, 24 })]
        [TestCase("The Series Title! - v01.Ch.001-002-003", "The Series Title!", 1, new[] { 1, 2, 3 })]
        [TestCase("Series Title! (2013) - v04.Ch.044-045 - Il 200 spettacolare episodio!", "Series Title! (2013)", 4, new[] { 44, 45 })]
        [TestCase("Series Title! (2013) - v04.Ch.044-045 - Il 200 spettacolare episodio! [Retail FHD] [ITA+ENG].cbz", "Series Title! (2013)", 4, new[] { 44, 45 })]
        [TestCase("13 Series Vol.1 Ch.2-3-4 [VTM]", "13 Series", 1, new[] { 2, 3, 4 })]
        [TestCase("Series T Vol.3 Ch.3 and 4", "Series T", 3, new[] { 3, 4 })]
        [TestCase("Series Title (v15.Ch.006-008) City Chapter", "Series Title", 15, new[] { 6, 7, 8 })]
        [TestCase("Series Title (v05.Ch.006-008 of 24) City Chapter", "Series Title", 5, new[] { 6, 7, 8 })]
        [TestCase("Series Title (v05.Ch.006-008_of_24) City Chapter", "Series Title", 5, new[] { 6, 7, 8 })]
        [TestCase("Series Title (v5.Ch.6-8.of.24) City Chapter", "Series Title", 5, new[] { 6, 7, 8 })]
        [TestCase("Series Title (v5.Ch.6-8.of.XX) City Chapter", "Series Title", 5, new[] { 6, 7, 8 })]
        [TestCase("Series.v101.Ch.001-002.Some.Title.Name.Retail.FHD-Release", "Series", 101, new[] { 1, 2 })]
        [TestCase("Series.2006.v101.Ch.001-002.Some.Title.Name.Retail.FHD-Release", "Series 2006", 101, new[] { 1, 2 })]

        [TestCase("Jujutsu Kaisen v01 Ch.001-007 (2021) (Digital) (1r0n)", "Jujutsu Kaisen", 1, new[] { 1, 2, 3, 4, 5, 6, 7 })]
        [TestCase("Blue Lock v03 Ch.018-026 (2024) (Digital) (danke-Empire)", "Blue Lock", 3, new[] { 18, 19, 20, 21, 22, 23, 24, 25, 26 })]
        [TestCase("[Unpaid Ferryman] Gamaran Shura v01 Ch.001-005 (2022) (Digital)", "Gamaran Shura", 1, new[] { 1, 2, 3, 4, 5 })]
        [TestCase("[sandoe41] Monster Musume Vol.01 Ch.001-004 (Digital)", "Monster Musume", 1, new[] { 1, 2, 3, 4 })]
        [TestCase("Yen.Press.-.Solo.Leveling.v14.Ch.001-003.2025.Retail.Comic.eBook-BitBook", "Solo Leveling", 14, new[] { 1, 2, 3 })]
        [TestCase("Capes_v01_Ch_004-006__2026___Digital___Zone-Empire_", "Capes", 1, new[] { 4, 5, 6 })]

        // Korean native markers
        [TestCase("원피스 108권 1-7화", "원피스", 108, new[] { 1, 2, 3, 4, 5, 6, 7 })]
        [TestCase("나루토 제1권 제1화-제10화", "나루토", 1, new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 })]
        [TestCase("작품 제1권 제2–3화", "작품", 1, new[] { 2, 3 })]
        [TestCase("작품 제1권 제2-제3화", "작품", 1, new[] { 2, 3 })]
        [TestCase("ワンピース 第10巻 第25話-第26話", "ワンピース", 10, new[] { 25, 26 })]
        [TestCase("Series Title 01 Ch 05-06", "Series Title", 1, new[] { 5, 6 })]
        [TestCase("Title Vol.1 Ch. 5 - 6", "Title", 1, new[] { 5, 6 })]
        [TestCase("Title Band 3 Kapitel 12-13", "Title", 3, new[] { 12, 13 })]
        [TestCase("Berserk Vol. 1 Ch. 12–13 - The Battle [Group]", "Berserk", 1, new[] { 12, 13 })]
        [TestCase("One Piece Vol. 02 Ch. 012-013 [Group].cbz", "One Piece", 2, new[] { 12, 13 })]
        [TestCase("One Piece Vol.02 Ch.012-013 - 2024 [Group]", "One Piece", 2, new[] { 12, 13 })]
        [TestCase("Berserk v01 c001-005v2 (Digital).cbz", "Berserk", 1, new[] { 1, 2, 3, 4, 5 })]
        [TestCase("Berserk v01 c001 - 005v2 [Group].cbz", "Berserk", 1, new[] { 1, 2, 3, 4, 5 })]
        [TestCase("Historys Strongest Disciple Kenichi_v11_c90-98.zip", "Historys Strongest Disciple Kenichi", 11, new[] { 90, 91, 92, 93, 94, 95, 96, 97, 98 })]
        [TestCase("Манга Том 1 3-4 Глава", "Манга", 1, new[] { 3, 4 })]
        [TestCase("ワンピース 第10巻 第25-26話", "ワンピース", 10, new[] { 25, 26 })]
        [TestCase("ワンピース 第10巻 第25~26話", "ワンピース", 10, new[] { 25, 26 })]
        [TestCase("Series.Title.V01C05C06.cbz", "Series Title", 1, new[] { 5, 6 })]
        [TestCase("Series Title - [02x01x02] - Scan.cbz", "Series Title", 2, new[] { 1, 2 })]
        public void should_parse_multiple_chapters(string postTitle, string title, int volume, int[] chapters)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.VolumeNumbers.Should().Equal(volume);
            result.ChapterNumbers.Should().BeEquivalentTo(chapters);
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("Chainsaw Man - Vol05-Vol06 Ch35-Ch52 Digital HQ", "Chainsaw Man", new[] { 5, 6 }, 35, 52)]
        [TestCase("Series Title - Vol05-Vol07 Ch35-Ch60 Scan MQ", "Series Title", new[] { 5, 6, 7 }, 35, 60)]
        [TestCase("Series Title - Vol05-Vol06Ch35-Ch52 Scan MQ", "Series Title", new[] { 5, 6 }, 35, 52)]
        [TestCase("Series Title - Volume 5-Volume 6 Chapter 35-52", "Series Title", new[] { 5, 6 }, 35, 52)]
        [TestCase("Series Title - Vol05-Vol06 Ch35-36-37 Scan MQ", "Series Title", new[] { 5, 6 }, 35, 37)]
        [TestCase("Series Title - Vol05-Vol06 Ch35 Ch36 Ch37 Scan MQ", "Series Title", new[] { 5, 6 }, 35, 37)]
        [TestCase("Series Title - Vol05-Vol06 Ch35-Ch36-Ch37 Scan MQ", "Series Title", new[] { 5, 6 }, 35, 37)]
        [TestCase("South Park - 15-16x06-07-08", "South Park", new[] { 15, 16 }, 6, 8)]
        [TestCase("South Park - 15-16x06x07x08", "South Park", new[] { 15, 16 }, 6, 8)]
        [TestCase("South Park - 15-16x06-x07-x08", "South Park", new[] { 15, 16 }, 6, 8)]
        [TestCase("South Park - 15-16x06-x08", "South Park", new[] { 15, 16 }, 6, 8)]
        [TestCase("Series Title - Vol05-Vol06Ch35Ch36Ch37 Scan MQ", "Series Title", new[] { 5, 6 }, 35, 37)]
        [TestCase("Series Title - Vol05-Vol06 - Ch35 - Ch36 - Ch37", "Series Title", new[] { 5, 6 }, 35, 37)]
        [TestCase("South Park - 15-16.x06-08", "South Park", new[] { 15, 16 }, 6, 8)]
        [TestCase("South Park - 15-16 x06 x07 x08", "South Park", new[] { 15, 16 }, 6, 8)]
        [TestCase("[Group] Chainsaw Man - Vol05-Vol06 Ch35-Ch52", "Chainsaw Man", new[] { 5, 6 }, 35, 52)]
        [TestCase("Series - Vol01-Vol02 Ch01-Ch08 C2C", "Series", new[] { 1, 2 }, 1, 8)]
        [TestCase("Series - Vol01-Vol02 Ch01-Ch08-C2C", "Series", new[] { 1, 2 }, 1, 8)]
        [TestCase("South Park (V15-V16C06-08)", "South Park", new[] { 15, 16 }, 6, 8)]
        [TestCase("Series Title - Vol.00-01 Ch.001-012", "Series Title", new[] { 0, 1 }, 1, 12)]
        [TestCase("Series Title - v00-v01 c001-012", "Series Title", new[] { 0, 1 }, 1, 12)]
        [TestCase("Series Title Vol 5-6 Ch 35-52", "Series Title", new[] { 5, 6 }, 35, 52)]
        public void should_parse_volume_range_with_chapter_range(string postTitle, string title, int[] volumes, int firstChapter, int lastChapter)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.VolumeNumbers.Should().Equal(volumes);
            result.ChapterNumbers.Should().Equal(Enumerable.Range(firstChapter, lastChapter - firstChapter + 1).Select(c => (decimal)c));
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("Series Title - Issue#1 (2024) (Digital)", "Series Title", new[] { 1 })]
        [TestCase("Comic Book #5 (2023) (Digital)", "Comic Book", new[] { 5 })]
        [TestCase("Manga - #Issue12 (2025) (Digital)", "Manga", new[] { 12 })]
        [TestCase("Graphic Novel Issue2 (2024) (Digital)", "Graphic Novel", new[] { 2 })]
        [TestCase("Superhero i.42 (2026) (Digital)", "Superhero", new[] { 42 })]
        [TestCase("Villain - Issue#7-9 (2024) (Digital)", "Villain", new[] { 7, 8, 9 })]
        [TestCase("Adventure #3-5 (2023) (Digital)", "Adventure", new[] { 3, 4, 5 })]
        [TestCase("Fantasy - #Issue10-12 (2025) (Digital)", "Fantasy", new[] { 10, 11, 12 })]
        [TestCase("Sci-Fi i.8-10 (2026) (Digital)", "Sci-Fi", new[] { 8, 9, 10 })]
        [TestCase("Tonikaku Kawaii (Ch 59-67) (Ongoing)", "Tonikaku Kawaii", new[] { 59, 60, 61, 62, 63, 64, 65, 66, 67 })]
        [TestCase("Baketeriya ch01-05.zip", "Baketeriya", new[] { 1, 2, 3, 4, 5 })]
        [TestCase("Kimi no Koto ga Daidaidaidaidaisuki na 100-nin no Kanojo Chapter 1-10", "Kimi no Koto ga Daidaidaidaidaisuki na 100-nin no Kanojo", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 })]
        [TestCase("Bleach 001-003", "Bleach", new[] { 1, 2, 3 })]
        [TestCase("Adabana c00-02", "Adabana", new[] { 0, 1, 2 })]
        [TestCase("One Piece Ch. 100-110", "One Piece", new[] { 100, 101, 102, 103, 104, 105, 106, 107, 108, 109, 110 })]
        [TestCase("Historys Strongest Disciple Kenichi c101-108", "Historys Strongest Disciple Kenichi", new[] { 101, 102, 103, 104, 105, 106, 107, 108 })]
        [TestCase("Fullmetal Alchemist chapters 101-108.cbz", "Fullmetal Alchemist", new[] { 101, 102, 103, 104, 105, 106, 107, 108 })]
        [TestCase("Beelzebub_150-153b_RHS.zip", "Beelzebub", new[] { 150, 151, 152, 153 })]
        public void should_parse_issue_style_as_absolute_chapters(string postTitle, string title, int[] absoluteChapters)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.VolumeNumbers.Should().Equal(0);
            result.ChapterNumbers.Should().BeEmpty();
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().BeEquivalentTo(absoluteChapters);
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("The Series And The Title - v42.Ch.10718 - Ch.10722", "The Series And The Title", 42, new[] { 10718, 10719, 10720, 10721, 10722 })]
        [TestCase("The Series And The Title - v42.Ch.10688 - Ch.10692", "The Series And The Title", 42, new[] { 10688, 10689, 10690, 10691, 10692 })]
        [TestCase("Series.v29.Ch.161-165.Scan.HD-FQM", "Series", 29, new[] { 161, 162, 163, 164, 165 })]
        [TestCase("Shortland.Series.v22.Ch.5363-5366.Scan.HD-Aquila", "Shortland Series", 22, new[] { 5363, 5364, 5365, 5366 })]
        [TestCase("Series Title - v01.Ch.101-120", "Series Title", 1, new[] { 101, 102, 103, 104, 105, 106, 107, 108, 109, 110, 111, 112, 113, 114, 115, 116, 117, 118, 119, 120 })]
        public void should_parse_high_chapter_numbers_as_absolute(string postTitle, string title, int volume, int[] absoluteChapters)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.VolumeNumbers.Should().Equal(volume);
            result.ChapterNumbers.Should().BeEmpty();
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().BeEquivalentTo(absoluteChapters);
            result.FullVolume.Should().BeFalse();
        }
    }
}
