using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class SingleChapterParserFixture : CoreTest
    {
        [TestCase("Series.Title.v02.Ch.015.Retail.HD-danke-Empire", "Series Title", 2, 15)]
        [TestCase("Series Title 01 Ch 05", "Series Title", 1, 5)]
        [TestCase("Series Title 01.Ch.05", "Series Title", 1, 5)]
        [TestCase("Series Title 01_C05", "Series Title", 1, 5)]
        [TestCase("Series Title 01 - C05", "Series Title", 1, 5)]
        [TestCase("Series.Title.v04.Ch.003.Retail.FHD-RARBG", "Series Title", 4, 3)]
        [TestCase("Series.and.a.Title.v01.Ch.003.Scan.HD-DIMENSION", "Series and a Title", 1, 3)]
        [TestCase("Series.and.a.Title.v01.Ch.013.Scan.HD-DIMENSION", "Series and a Title", 1, 13)]
        [TestCase("Series.and.a.Title.v10.Ch.013.Scan.HD-DIMENSION", "Series and a Title", 10, 13)]
        [TestCase("Series.Title.v04.Ch.005.Scan.SD-LOL", "Series Title", 4, 5)]
        [TestCase("Series.Title.v03.Ch.006.Scan.SD-WiDE", "Series Title", 3, 6)]
        [TestCase("Series.Title.v10.Ch.027.Scan.HD-2HD", "Series Title", 10, 27)]
        [TestCase("Series.Title.2010.v02.Ch.014.Scan.HD-LOL", "Series Title 2010", 2, 14)]
        [TestCase("Series Title 0 v01.Ch.019 Digital HD", "Series Title 0", 1, 19)]
        [TestCase("The Series Title v01.Ch.014 Retail FHD SURFER", "The Series Title", 1, 14)]
        [TestCase("Series Title v01.Ch.007 Scan SD", "Series Title", 1, 7)]
        [TestCase("Series.Title.v03.Ch.019.Scan.SD-OSiTV", "Series Title", 3, 19)]
        [TestCase("v03.Ch.009 Scan SD", "", 3, 9)]
        [TestCase("v05.Ch.010 Scan SD", "", 5, 10)]
        [TestCase("Series.Title.2009.v01.Ch.014.Scan.HD-LOL", "Series Title 2009", 1, 14)]
        [TestCase("Series.Title.1995.v03.Ch.020.Scan.HD-LOL", "Series Title 1995", 3, 20)]
        [TestCase(@"Series Title - v02.Ch.021 - 94 Chapters - Retail HD.cbz", "Series Title", 2, 21)]
        [TestCase(@"24-7 Series - Title - Road to the End - v01.Ch.003 - Chapter 3.cbz", "24-7 Series - Title - Road to the End", 1, 3)]
        [TestCase("Series.Title.Inc.v03.Ch.019.Scan.SD-OSiTV", "Series Title Inc", 3, 19)]
        [TestCase("Series Title-0 (2010) - v01.Ch.005 - Missing Title", "Series Title-0 (2010)", 1, 5)]
        [TestCase("Series Title-0 (2010) - v01.Ch.005 - Title", "Series Title-0 (2010)", 1, 5)]
        [TestCase("Series Title - v06.Ch.013 - Ch.5 [Retail SD]", "Series Title", 6, 13)]
        [TestCase("Series Title - v02.Ch.021 - 18-5-4", "Series Title", 2, 21)]
        [TestCase("Series.Title.v01.Ch.007.21.0.Chapter.Digital.FHD-KiNGS", "Series Title", 1, 7)]
        [TestCase("Series.Title.v05.Ch.025", "Series Title", 5, 25)]
        [TestCase("Series Title - v10.Ch.012 - 24 Hour Chapter [Scan SD]", "Series Title", 10, 12)]
        [TestCase("Series Title v01.Ch.006 Bonus Chapter Scan SD SPRiNTER", "Series Title", 1, 6)]
        [TestCase("24 7 Series-Title - Road to the End Part01 Retail HD ORENJI", "24 7 Series-Title - Road to the End", 1, 1)]
        [TestCase("24 7 Series-Title - Road to the End Part 02 Retail HD ORENJI", "24 7 Series-Title - Road to the End", 1, 2)]
        [TestCase("24-7 Series-Title - Road to the End - v01.Ch.001 - Part 1", "24-7 Series-Title - Road to the End", 1, 1)]
        [TestCase("v06.Ch.002-Chapter-(Playing With Art) - [DarkData]", "", 6, 2)]
        [TestCase("v06.Ch.003-Chapter-(Number Ones) - [DarkData]", "", 6, 3)]
        [TestCase("Series Title v02.Ch.021 18 5 4 Digital FHD EbP", "Series Title", 2, 21)]
        [TestCase("v01.Ch.004 - Chapter Title - Digital FHD", "", 1, 4)]
        [TestCase("manga.v03.Ch.005.scan.sd-m00tv", "manga", 3, 5)]
        [TestCase("manga.2009.v04.Ch.016.scan.hd-lol", "manga 2009", 4, 16)]
        [TestCase("manga.six-0.2010.v02.Ch.017.scan.hd-lol", "manga six-0 2010", 2, 17)]
        [TestCase("Series Title - v36.Ch.018 - I Love to Read", "Series Title", 36, 18)]
        [TestCase("Series_Title!_-_v07.Ch.006_-_The_Scarlett_Chapter_[Scan SD]", "Series Title!", 7, 6)]
        [TestCase("Series_Title_-_v01.Ch.001_-_Live_and_Learn_[Scan-HD]", "Series Title", 1, 1)]
        [TestCase("Top Series - v07.Ch.003 - 2005.11.70", "Top Series", 7, 3)]
        [TestCase("Series.v04.Ch.009.Chapter.Name.Digital.FHD-ECI", "Series", 4, 9)]
        [TestCase("v08.Ch.020 50-50 Chapter [Retail SD]", "", 8, 20)]
        [TestCase("Series v08.Ch.020 50-50 Chapter [Retail SD]", "Series", 8, 20)]
        [TestCase("v02.Ch.010 6-50 to Arc [Scan SD]", "", 2, 10)]
        [TestCase("Series & Comics v02.Ch.010 6-50 to Arc [Scan SD]", "Series & Comics", 2, 10)]
        [TestCase("The_Big_Series_Title_-_v06.Ch.012_-_The_Chapter_[Scan-HD]", "The Big Series Title", 6, 12)]
        [TestCase("Series_Title.v19.Ch.006.Scan_HD-FoV", "Series Title", 19, 6)]
        [TestCase("Series.v03.Ch.010.Chapter.Digital.FHD-CROM.cbz", "Series", 3, 10)]
        [TestCase("(Series of Title v03.Ch.010 - \"Series of Title Volume 3 Chapter 10\"", "Series of Title", 3, 10)]
        [TestCase("Series.Hunters.Galaxy.v05.Ch.07.Scan.HD", "Series Hunters Galaxy", 5, 07)]
        [TestCase("Series.Hunters.Galaxy.v05.Ch.067.Scan.HD", "Series Hunters Galaxy", 5, 67)]
        [TestCase("Series.v01.Ch.020.Retail.FHD-DEiMOS", "Series", 1, 20)]
        [TestCase("Series.v01.Ch.004.2-45.PM.[Scan-HD].cbz", "Series", 1, 4)]
        [TestCase("v01.Ch.004", "", 1, 4)]
        [TestCase("10 Lines You Know About Code v02.Ch.004 Scan SD-AFG", "10 Lines You Know About Code", 2, 4)]
        [TestCase("30 Series - v01.Ch.001.cbz", "30 Series", 1, 1)]
        [TestCase("666 Series Title - v01.Ch.001", "666 Series Title", 1, 1)]
        [TestCase("Series 13 - v01.Ch.001", "Series 13", 1, 1)]
        [TestCase("Don't Ever Trust The B---- in Code 23.v01.Ch.001", "Don't Ever Trust The B---- in Code 23", 1, 1)]
        [TestCase("Series Title 13.v01.Ch.001", "Series Title 13", 1, 1)]
        [TestCase("Never.Trust.The.B----.in.Code.23.v01.Ch.001", "Never Trust The B---- in Code 23", 1, 1)]
        [TestCase("42 v01.Ch.001", "42", 1, 1)]
        [TestCase("69.v01.Ch.001", "69", 1, 1)]
        [TestCase("Series - v02.Ch.012 - [Retail FHD].cbz", "Series", 2, 12)]
        [TestCase("Series - v02.Ch.004 - New Chapter [Retail FHD].cbz", "Series", 2, 4)]
        [TestCase("Top Series - v06.Ch.011 - 2005.08.07", "Top Series", 6, 11)]
        [TestCase("[ www.Torrenting.com ] - Series.2012.v02.Ch.017.Scan.HD-DIMENSION", "Series 2012", 2, 17)]
        [TestCase("Series.2012.v02.Ch.018.Scan.HD-DIMENSION.cbz", "Series 2012", 2, 18)]
        [TestCase("Series - Volume 1 - Chapter 01 (Resolution).cbz", "Series", 1, 1)]

        // [TestCase("Series - v01.Ch.001 - Genesis 101 [Scan-HD]", "Series", 1, 1)]
        [TestCase("Series.2012.v02.Ch.014.Scan.HD-DIMENSION [PublicHD].cbz", "Series 2012", 2, 14)]
        [TestCase("20-1.2014.v02.Ch.001.Scan.HD-CROOKS", "20-1 2014", 2, 1)]
        [TestCase("Series - v01.Ch.009 - Debate 109", "Series", 1, 9)]
        [TestCase("Series - v02.Ch.002 - My Maserati Does 185", "Series", 2, 2)]
        [TestCase("v06.Ch.013 - The Series Title 100th Chapter Special", "", 6, 13)]
        [TestCase("The Series And the Title - v42.Ch.01 - 2015-01-27", "The Series And the Title", 42, 1)]
        [TestCase("The Series And the Title - v41.Ch.078 - 2014-08-15", "The Series And the Title", 41, 78)]
        [TestCase("The Series And the Title - v42.Ch.091 - 2015-01-27", "The Series And the Title", 42, 91)]
        [TestCase("Series Title [v01.Ch.005] Chapter Title", "Series Title", 1, 5)]
        [TestCase("Series Title Volume 01 Chapter 05 720p", "Series Title", 1, 5)]
        [TestCase("The Series And the Title - v42.Ch.13 - 2015-07-20.cbz", "The Series And the Title", 42, 13)]
        [TestCase("Series.v01.Ch.003.scan.hd[ettv].cbz", "Series", 1, 3)]
        [TestCase("Series - v01.Ch.002 - The Chapter Prince - [itz_theo]", "Series", 1, 2)]
        [TestCase("Series (2009) - [v06.Ch.016] - Room 147.cbz", "Series (2009)", 6, 16)]
        [TestCase("grp-manga-v01.Ch.011-Retail.FHD", "grp-manga", 1, 11)]
        [TestCase("grp-manga-v01.Ch.011-scan.hd", "grp-manga", 1, 11)]
        [TestCase("Series!.v016.Ch.014", "Series!", 16, 14)]
        [TestCase("Series!.v16.Ch.014", "Series!", 16, 14)]
        [TestCase("John Smith The Series Title 5of9 Scan HD-HANDJOB", "John Smith The Series Title", 1, 5)]
        [TestCase("Red Series - v02.Ch.006 - Parallel Arc", "Red Series", 2, 6)]
        [TestCase("The 100000 Series Title 2016 v01.Ch.005 Scan HD-W4F", "The 100000 Series Title 2016", 1, 5)]
        [TestCase("Series v01.Ch.002 (22 October 2016) Retail HD", "Series", 1, 2)]
        [TestCase("Short.Series.v26.Ch.022.Scan.HD-FiHTV", "Short Series", 26, 22)]
        [TestCase("Series 104 - v01.Ch.007 The Chapter [Scan SD]", "Series 104", 1, 7)]
        [TestCase("Plus Series la title - v14.Ch.33 FRENCH WEBRIP", "Plus Series la title", 14, 33)]
        [TestCase("Plus Series la title - v14.Ch.033 FRENCH WEBRIP", "Plus Series la title", 14, 33)]
        [TestCase("The Series - v01.Ch.002 - Chapter Title Retail-FHD [EN+FR+ES+PT]", "The Series", 1, 2)]
        [TestCase("Series Title - v01.Ch.001 - Day 100 [Scan SD]", "Series Title", 1, 1)]
        [TestCase("Series.Title.v01.Ch.01.Retail.FHD-Ocularr", "Series Title", 1, 1)]
        [TestCase("Series.Title.v01.C.01.Retail.FHD-Ocularr", "Series Title", 1, 1)]
        [TestCase("Series.Title.v01.Ch01.Retail.FHD-Ocularr", "Series Title", 1, 1)]
        [TestCase("Series.Title.v01.C01.Retail.FHD-Ocularr", "Series Title", 1, 1)]
        [TestCase("Series.Title.v01Ch01.Retail.FHD-Ocularr", "Series Title", 1, 1)]
        [TestCase("Series Title - v01.Ch.001 [Castellano]", "Series Title", 1, 1)]
        [TestCase("Series Title - [v02.Ch.001] - Chapter 1", "Series Title", 2, 1)]
        [TestCase("Series.Title.Of.v01.Ch.001.cbz", "Series Title Of", 1, 1)]
        [TestCase("[RlsGrp] Series Title - v01.Ch.027 - 24-Hour", "Series Title", 1, 27)]
        [TestCase("[Group] Series Title V03 C02 [Digital]", "Series Title", 3, 2)]
        [TestCase("Series Title - v02.Ch.001 1920x910", "Series Title", 2, 1)]
        [TestCase("Series Title - v20.Ch.027 [027] [2020-10-11] - Chapter Title", "Series Title", 20, 27)]
        [TestCase("Series Title - v10.Ch.094 [094] [2010-02-28] - Chapter Title [720p]", "Series Title", 10, 94)]
        [TestCase("Series Title 1x1", "Series Title", 1, 1)]
        [TestCase("1x1", "", 1, 1)]
        [TestCase("Series Title [2022] [v25.Ch.013] [PL] [Retail HD] [cbz] ", "Series Title [2022]", 25, 13)]
        [TestCase("Series T Vol.3 Ch.3", "Series T", 3, 3)]
        [TestCase("[Sequential Chap] Series Title! v01.Ch.009 [Digital FHD] - Chapter 9 (The Series Title)", "Series Title!", 1, 9)]
        [TestCase("[Sequential Chap] Series Title! v01.Ch.012 [Digital FHD] - Chapter 12 (The Series Title)", "Series Title!", 1, 12)]
        [TestCase("SeriesTitle-v16.Ch.008-Retail.FHD-0.cbz", "SeriesTitle", 16, 8)]
        [TestCase("Manga-v07.Ch.012-Chapter_Name-[Retail-FHD].cbz", "Manga", 7, 12)]
        [TestCase("TheManga-v12.Ch.013-3_Acts_of_God.cbz", "TheManga", 12, 13)]
        [TestCase("Series.Title.v010.Ch.016.Scan.HD-DIMENSION", "Series Title", 10, 16)]
        [TestCase("Series.Title.2006.v006.Ch.018.Some.Chapter.Name-Part.1.Digital.FHD-Release", "Series Title 2006", 6, 18)]
        [TestCase("[SubsPlus+] Series no Chill - v02.Ch.001 (Digital FHD)", "Series no Chill", 2, 1)]
        [TestCase("[SubsPlus+] Series no Chill - v02.Ch.001v2 (Digital FHD)", "Series no Chill", 2, 1)]
        [TestCase("[VARYG] Series Title at Age 29 v01.Ch.003 Chapter Title Retail FHD (Multi-Subs)", "Series Title at Age 29", 1, 3)]
        [TestCase("Vol.3Chap.3 - Seventeen Pages [Retail FHD]", "", 3, 3)]
        [TestCase("V3C3 - Part 3 Seventeen Pages [Retail FHD]", "", 3, 3)]
        [TestCase("v03Ch03 - Part 3 Seventeen Pages [Retail FHD]", "", 3, 3)]
        [TestCase("vol3C3 - Part 3 Seventeen Pages [Retail FHD]", "", 3, 3)]
        [TestCase("volume03chap03 - Part 3 Seventeen Pages [Retail FHD]", "", 3, 3)]

        // Japanese native markers (巻 = volume, 話 = chapter)
        [TestCase("シリーズタイトル 第10巻 第25話", "シリーズタイトル", 10, 25)]
        [TestCase("シリーズタイトル-第10巻 第25話", "シリーズタイトル", 10, 25)]
        [TestCase("シリーズタイトル - 第10巻 第25話", "シリーズタイトル", 10, 25)]

        // Korean native markers (권 = volume, 화 = chapter)
        [TestCase("시리즈 제목 10권 25화", "시리즈 제목", 10, 25)]
        [TestCase("시리즈 제목 1권 제1화", "시리즈 제목", 1, 1)]
        [TestCase("시리즈 제목 2권 제3회", "시리즈 제목", 2, 3)]
        [TestCase("시리즈 제목 제1권 제 2화", "시리즈 제목", 1, 2)]
        [TestCase("시리즈 제목1권 제1화", "시리즈 제목", 1, 1)]
        [TestCase("시리즈 제목 제 1 권 제1화", "시리즈 제목", 1, 1)]

        // Chinese native markers (卷 = volume, 话 = chapter)
        [TestCase("系列标题 第10卷 第25话", "系列标题", 10, 25)]

        // Thai native markers (เล่ม = volume, บทที่/ตอนที่ = chapter)
        [TestCase("ชื่อซีรีส์ เล่ม 10 บทที่ 25", "ชื่อซีรีส์", 10, 25)]
        [TestCase("ชื่อซีรีส์ เล่มที่ 7 ตอนที่ 50", "ชื่อซีรีส์", 7, 50)]

        // Russian native markers (Том = volume, Глава = chapter)
        [TestCase("Название серии Том 10 Глава 25", "Название серии", 10, 25)]
        [TestCase("Название серии Тома 7 Главы 50", "Название серии", 7, 50)]

        // [TestCase("", "", 0, 0)]
        [TestCase("Series Title Vol.03 Cap.012", "Series Title", 3, 12)]
        [TestCase("[Group]_Series_Title_v01_c012.11_[Digital].cbz", "Series Title", 1, 12.11)]
        [TestCase("[Group]_Series_Title_v01_c012.50_[Digital].cbz", "Series Title", 1, 12.5)]
        [TestCase("Series Title Band 1 Kapitel 3", "Series Title", 1, 3)]
        [TestCase("Series Title Bd. 1 Kapitel 3.5", "Series Title", 1, 3.5)]
        [TestCase("Series.Title.v01.c012.11.[Group].cbz", "Series Title", 1, 12.11)]
        [TestCase("Series Title v01 c012.11-Extra [Group]", "Series Title", 1, 12.11)]
        [TestCase("Series Title v01.05.cbz", "Series Title", 1, 5)]
        [TestCase("Series Title Vol12 ch76", "Series Title", 12, 76)]
        [TestCase("Series_Title_v02_ch11_[Taruby]_v1.3.zip", "Series Title", 2, 11)]
        [TestCase("Series_Title_v01_c01[Bakayarou-Kuu].rar", "Series Title", 1, 1)]
        [TestCase("Series Title. - Vol. 06 Ch. 034.5", "Series Title", 6, 34.5)]
        [TestCase("The 100 Series Title, Other, Third, Fourth, Fifth and Sixth - Vol. 03 Ch. 023.5 - Volume 3 Extras.cbz", "The 100 Series Title, Other, Third, Fourth, Fifth and Sixth", 3, 23.5)]
        [TestCase("Series Title - Vol. 5 Ch. 20 - Vol.10 Special", "Series Title", 5, 20)]
        [TestCase("Series Title - Vol 11 Chapter 050 Chapter Title, Again!.cbz", "Series Title", 11, 50)]
        [TestCase("Series Title - Volume 005 - Chapter 026.cbz", "Series Title", 5, 26)]
        [TestCase("Series Title v02 c003 - The Chapter Title (2) [JS Scans]", "Series Title", 2, 3)]
        [TestCase("Series Title - v4 c20.5 [batoto]", "Series Title", 4, 20.5)]
        [TestCase("Series No Title - Vol.01 Chapter 029 8 Years Ago", "Series No Title", 1, 29)]
        [TestCase("[Hidoi]_SERIES_TITLE_vol01_chp02.rar", "SERIES TITLE", 1, 2)]
        [TestCase("Series Title v01 Chp.02", "Series Title", 1, 2)]
        [TestCase("S v02 Ch. 001 - Chapter-Title, Part 1", "S", 2, 1)]
        [TestCase("Series Title Vol. 0001 Ch. 0001 - Galactica Scanlations (gb)", "Series Title", 1, 1)]
        [TestCase("Series Title12 (Volume Title 12) Vol. 0001 Ch. 0001 - Reiwa Scans (gb)", "Series Title12 (Volume Title 12)", 1, 1)]
        [TestCase("Series Title Chapter 001 Volume 002", "Series Title", 2, 1)]
        [TestCase("Series Title Chapter 003 Volume 001.cbz", "Series Title", 1, 3)]
        [TestCase("Series Title - Volume 1 Chapter 1 - Volume 2 Preview", "Series Title", 1, 1)]
        [TestCase("Series Title v01 Ch. 004 [2024-01-01]", "Series Title", 1, 4)]
        [TestCase("Series Title v01 Ch.  004 [2024-01-01]", "Series Title", 1, 4)]
        [TestCase("Series Title - Volume 1 Chapter 1 Volume 2 Preview", "Series Title", 1, 1)]
        [TestCase("Series Title v01 Chp 004 [2024-01-01]", "Series Title", 1, 4)]
        [TestCase("Series Title Band 1 Chapter 1 Volume 2 Preview", "Series Title", 1, 1)]
        [TestCase("漫画卷2第25话", "漫画", 2, 25)]
        [TestCase("卷2第25话", "", 2, 25)]
        [TestCase("Series Title V01C05.cbz", "Series Title", 1, 5)]
        [TestCase("Series Title - [02x01] - Scan.cbz", "Series Title", 2, 1)]
        [TestCase("My Series.Title -- V01C05.cbz", "My Series Title", 1, 5)]
        [TestCase("puorG.900.hC.80.loV.seireS.ehT.cbz", "The Series", 8, 9)]
        [TestCase("Series.Title.V01C05.C2C.cbz", "Series Title", 1, 5)]
        [TestCase("Series Title_V01C05_C2C_Digital.cbz", "Series Title", 1, 5)]
        [TestCase("Series Title Vol 1 Chap 3", "Series Title", 1, 3)]
        [TestCase("Series Title v01 Chap 3", "Series Title", 1, 3)]
        [TestCase("Series Title Vol.2 Ch.5", "Series Title", 2, 5)]
        [TestCase("Series Title Vol. 3, Ch. 12", "Series Title", 3, 12)]
        [TestCase("Series Title v02 c010", "Series Title", 2, 10)]
        [TestCase("[Group] Series Title V2 - Ch.001", "Series Title", 2, 1)]
        [TestCase("Series Title 01 c001", "Series Title", 1, 1)]
        public void should_parse_single_chapter(string postTitle, string title, int volumeNumber, decimal chapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ChapterNumbers.Should().HaveCount(1);
            result.VolumeNumbers.Should().Equal(volumeNumber);
            result.ChapterNumbers.First().Should().Be(chapterNumber);
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("221208 ABC123 Series Title Volume 39 ch11.cbz", "ABC123 Series Title", 39, 11)]
        public void should_parse_japanese_variety_show_format(string postTitle, string title, int volumeNumber, int chapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ChapterNumbers.Should().HaveCount(1);
            result.VolumeNumbers.Should().Equal(volumeNumber);
            result.ChapterNumbers.First().Should().Be(chapterNumber);
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("221208 ABC123 Series Title ch34[Digital FHD].cbz", "ABC123 Series Title", 34)]
        [TestCase("221205 ABC123 17研究所！ #17.cbz", "ABC123 17研究所！", 17)]
        [TestCase("221201 Series Title! ABC123 ch219[Scan HD].cbz", "Series Title! ABC123", 219)]
        [TestCase("221206 Series Title! ch08(Tanaka Miku).cbz", "Series Title!", 8)]
        [TestCase("210810 ABC123 Series Title ch05.cbz", "ABC123 Series Title", 5)]
        [TestCase("221204 系列标题 ch389.cbz", "系列标题", 389)]
        public void should_parse_japanese_variety_show_format_absolute(string postTitle, string title, int absoluteChapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.AbsoluteChapterNumbers.Should().HaveCount(1);
            result.AbsoluteChapterNumbers.First().Should().Be(absoluteChapterNumber);
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("Test Manga v01 Ch.12.5.cbz", "Test Manga", 1, 12.5)]
        [TestCase("Series Title v01.Ch.011.5 [SP]-Chapter Title", "Series Title", 1, 11.5)]
        [TestCase("Series_Title_v01_Ch.10.0_[SP]", "Series Title", 1, 10)]
        [TestCase("Comic.Book v02 - Ch.25.5 [Extra]", "Comic Book", 2, 25.5)]
        [TestCase("Manga-Name_v03_Ch.42.0[Omake]", "Manga-Name", 3, 42)]
        [TestCase("Graphic_Novel.v04.Ch.5.5[SP]", "Graphic Novel", 4, 5.5)]
        [TestCase("Series_Title v05-Ch.75.5 [Extra]", "Series Title", 5, 75.5)]
        [TestCase("Fantasy.Quest_v07_Ch.12.5[SP]", "Fantasy Quest", 7, 12.5)]
        [TestCase("SciFi-Saga.v08-Ch.33.5[Extra]", "SciFi-Saga", 8, 33.5)]
        [TestCase("Mystery_Case_v09.Ch.88.5 [SP]", "Mystery Case", 9, 88.5)]
        [TestCase("Drama.Series v11 - Ch.7.5 [Extra]", "Drama Series", 11, 7.5)]
        [TestCase("Romance.Story_v12_Ch.99.5[SP]", "Romance Story", 12, 99.5)]
        [TestCase("SuperheroEpic_v14.Ch.3.5[Omake]", "SuperheroEpic", 14, 3.5)]
        public void should_parse_0_5_decimal_chapter_number(string postTitle, string title, int volumeNumber, decimal chapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ChapterNumbers.Should().HaveCount(1);
            result.VolumeNumbers.Should().Equal(volumeNumber);
            result.ChapterNumbers.First().Should().Be(chapterNumber);
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
            result.Special.Should().Be(postTitle.Contains('['));
            result.IsChapterPart.Should().BeFalse();
            result.ChapterPart.Should().BeNull();
        }

        [TestCase("Test Manga v01 Ch.12.6.cbz", 12.6)]
        [TestCase("Test Manga v01 Ch.12.7.cbz", 12.7)]
        [TestCase("Test Manga v01 Ch.12.11.cbz", 12.11)]
        [TestCase("Test Manga v01 Ch.12.0.cbz", 12)]
        [TestCase("Test Manga v01 Ch.12.50.cbz", 12.5)]
        public void should_parse_other_fractions_as_chapter_number(string title, decimal chapter)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be("Test Manga");
            result.ChapterNumbers.Should().Equal(chapter);
            result.IsChapterPart.Should().BeFalse();
        }

        [TestCase("Series_Title_v01_Ch.10.1", "Series Title", 1, 10, 1)]
        [TestCase("Comic.Book v02 - Ch.25.2", "Comic Book", 2, 25, 2)]
        [TestCase("Manga-Name_v03_Ch.42.3", "Manga-Name", 3, 42, 3)]
        [TestCase("Graphic_Novel.v04.Ch.5.4", "Graphic Novel", 4, 5, 4)]
        [TestCase("Series_Title v05-Ch.75.1", "Series Title", 5, 75, 1)]
        [TestCase("Fantasy.Quest_v07_Ch.12.3", "Fantasy Quest", 7, 12, 3)]
        [TestCase("SciFi-Saga.v08-Ch.33.4", "SciFi-Saga", 8, 33, 4)]
        [TestCase("Mystery_Case_v09.Ch.88.1", "Mystery Case", 9, 88, 1)]
        [TestCase("Drama.Series v11 - Ch.7.3", "Drama Series", 11, 7, 3)]
        [TestCase("Romance.Story_v12_Ch.99.4", "Romance Story", 12, 99, 4)]
        [TestCase("SuperheroEpic_v14.Ch.3.2", "SuperheroEpic", 14, 3, 2)]
        [TestCase("Detective-Case_v15 Ch.44.3", "Detective-Case", 15, 44, 3)]
        [TestCase("Legend.Of.Heroes v17 - Ch.8.1", "Legend Of Heroes", 17, 8, 1)]
        [TestCase("Cyberpunk_v19 Ch.22.3", "Cyberpunk", 19, 22, 3)]
        [TestCase("PostApocalyptic_v20.Ch.60.4", "PostApocalyptic", 20, 60, 4)]
        [TestCase("Isekai-Adventure v21 Ch.11.1", "Isekai-Adventure", 21, 11, 1)]
        [TestCase("No.Spaces_v22Ch.9.2", "No Spaces", 22, 9, 2)]
        [TestCase("Series Title - Vol 2 Ch 1.1 - Volume 4 Omakes", "Series Title", 2, 1, 1)]
        [TestCase("Series_&_Title_-_Chapter_Title_v1_c1.1.cbz", "Series & Title - Chapter Title", 1, 1, 1)]
        [TestCase("Series Title Chapter 001.2 Volume 002", "Series Title", 2, 1, 2)]
        public void should_parse_decimal_chapter_number_as_chapter_part(string postTitle, string title, int volumeNumber, int chapterNumber, int fraction)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ChapterNumbers.Should().HaveCount(1);
            result.VolumeNumbers.Should().Equal(volumeNumber);
            result.ChapterNumbers.First().Should().Be(chapterNumber);
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
            result.IsChapterPart.Should().BeTrue();
            result.ChapterPart.Should().Be(fraction);
        }

        // [TestCase("Manga.Title.v06.Ch.001b.Fade.Out.Fade.in.Part.2.Digital.FHD-FLUX", "Manga Title", 6, 1, 0, 2)]
        [TestCase("Comic.Title.v03.Ch.005.Part.1.of.2.Digital-HQ", "Comic Title", 3, 5, 2, 1)]
        [TestCase("Series.Title.v02.Ch.008[1/3].Digital-Scan", "Series Title", 2, 8, 3, 1)]
        [TestCase("Book.Name.v01.Ch.012.Part.A.Digital-Group", "Book Name", 1, 12, 0, 1)]
        [TestCase("Story.Title.v04.Ch.009.Fade.Out.Part.1.Digital", "Story Title", 4, 9, 0, 1)]
        [TestCase("Graphic.Novel.v05.Ch.015.Part.2/3.Digital", "Graphic Novel", 5, 15, 3, 2)]
        [TestCase("Series.Title.v07.Ch.020.Side.A.Digital", "Series Title", 7, 20, 0, 1)]
        [TestCase("Series.Title.v08.Ch.025.Part.1.of.4.Digital", "Series Title", 8, 25, 4, 1)]
        [TestCase("Villain.Chronicles.v09.Ch.030[2/5].Digital", "Villain Chronicles", 9, 30, 5, 2)]
        [TestCase("Fantasy.Quest.v10.Ch.035.Fade.In.Part.2.Digital", "Fantasy Quest", 10, 35, 0, 2)]
        [TestCase("Sci-Fi.Saga.v11.Ch.040.Part.B.Digital", "Sci-Fi Saga", 11, 40, 0, 2)]
        [TestCase("Mystery.Case.v12.Ch.045.Part.3.of.6.Digital", "Mystery Case", 12, 45, 6, 3)]
        [TestCase("Action.Comic.v13.Ch.050.Part.1/2.Fade.Out.Digital", "Action Comic", 13, 50, 2, 1)]
        [TestCase("Drama.Series.v14.Ch.055.Part.2.of.2.Digital", "Drama Series", 14, 55, 2, 2)]
        [TestCase("Romance.Story.v15.Ch.060.Side.B.Digital", "Romance Story", 15, 60, 0, 2)]
        [TestCase("Horror.Tales.v16.Ch.065.Part.1.of.3.Fade.In.Digital", "Horror Tales", 16, 65, 3, 1)]
        [TestCase("Superhero.Epic.v17.Ch.070.Part.2/4.Digital", "Superhero Epic", 17, 70, 4, 2)]
        [TestCase("Detective.Case.v18.Ch.075.Part.C.Digital", "Detective Case", 18, 75, 0, 3)]
        [TestCase("Thrilled.Chase.v19.Ch.080[3/5].Fade.Out.Digital", "Thrilled Chase", 19, 80, 5, 3)]
        [TestCase("Legend.Of.Heroes.v20.Ch.085.Part.1.of.5.Fade.In.Digital", "Legend Of Heroes", 20, 85, 5, 1)]
        [TestCase("Series Title Vol. 02 Ch. 012 (Part 2 of 3)", "Series Title", 2, 12, 3, 2)]
        public void should_parse_chapter_part(string postTitle, string title, int volumeNumber, int chapterNumber, int chapterPartTotal, int chapterPart)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ChapterNumbers.Should().HaveCount(1);
            result.VolumeNumbers.Should().Equal(volumeNumber);
            result.ChapterNumbers.First().Should().Be(chapterNumber);
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
            result.IsChapterPart.Should().BeTrue();
            result.ChapterPart.Should().Be(chapterPart);

            if (chapterPartTotal == 0)
            {
                result.ChapterPartTotal.Should().BeNull();
            }
            else
            {
                result.ChapterPartTotal.Should().Be(chapterPartTotal);
            }
        }

        [TestCase("Series Title - c083a (2024) [Group]", "Series Title", 83, 1, 0)]
        [TestCase("Series Title Chapter 83b", "Series Title", 83, 2, 0)]
        [TestCase("Series Title Ch. 83 Part 1", "Series Title", 83, 1, 0)]
        [TestCase("Series Title - c083 Part 2 [Group]", "Series Title", 83, 2, 0)]
        [TestCase("Series Title - Chapter 83 [1/2]", "Series Title", 83, 1, 2)]
        [TestCase("Series Title 100 - c050a", "Series Title 100", 50, 1, 0)]
        [TestCase("Series Title C3-title - c083a [Group]", "Series Title C3-title", 83, 1, 0)]
        [TestCase("Series Title Ch. 5b", "Series Title", 5, 2, 0)]
        [TestCase("Series Title Ch. 100 (Part 2 of 3) [Group]", "Series Title", 100, 2, 3)]
        [TestCase("Series Title Ch. 100 (Part 2) [Group]", "Series Title", 100, 2, 0)]
        [TestCase("Series Title Ch. 100 (Pt. 2) [Group]", "Series Title", 100, 2, 0)]
        [TestCase("Series Title 153b", "Series Title", 153, 2, 0)]
        [TestCase("Series_Title_153b_RHS.zip", "Series Title", 153, 2, 0)]
        [TestCase("Series Title 153a", "Series Title", 153, 1, 0)]
        public void should_parse_chapter_part_without_volume_as_absolute(string postTitle, string title, int chapterNumber, int chapterPart, int chapterPartTotal)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.VolumeNumbers.Should().Equal(0);
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().Equal(chapterNumber);
            result.IsMiniSeries.Should().BeFalse();
            result.IsChapterPart.Should().BeTrue();
            result.ChapterPart.Should().Be(chapterPart);
            result.ChapterPartTotal.Should().Be(chapterPartTotal == 0 ? null : chapterPartTotal);
        }

        [TestCase("Series Title - c083 [Digital c2c]")]
        [TestCase("Series Title - c083 (Digital) (c2c) [Group]")]
        [TestCase("Series Title - c083 c2c [Group]")]
        [TestCase("Series Title - 083 c2c [Group]")]
        [TestCase("Series Title - c083 (2024) (c2c) [Group]")]
        public void should_not_parse_part_letter_from_tags(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be("Series Title");
            result.AbsoluteChapterNumbers.Should().Equal(83);
            result.IsChapterPart.Should().BeFalse();
        }

        [Test]
        public void should_parse_part_letter_chapter_with_subgroup()
        {
            var result = Parser.Parser.ParseTitle("[Group] Series Title - c083a");
            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be("Series Title");
            result.AbsoluteChapterNumbers.Should().Equal(83);
            result.ChapterPart.Should().Be(1);
            result.ReleaseGroup.Should().Be("Group");
        }

        [TestCase("Series Title v05 c083a [Group]", 5, 83, 1)]
        [TestCase("Series Title Vol. 05 - Ch. 083b [Group]", 5, 83, 2)]
        public void should_parse_letter_chapter_part_with_volume(string postTitle, int volumeNumber, int chapterNumber, int chapterPart)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be("Series Title");
            result.VolumeNumbers.Should().Equal(volumeNumber);
            result.ChapterNumbers.Should().Equal(chapterNumber);
            result.IsChapterPart.Should().BeTrue();
            result.ChapterPart.Should().Be(chapterPart);
        }

        [TestCase("Series.Title.v03.Ch.115.Scan.SD-OSiTV", "Series Title", 3, 115)]
        [TestCase("The Series And the Title - v42.Ch.113 - 2015-07-20.cbz", "The Series And the Title", 42, 113)]
        [TestCase("Series Title - v20.Ch.142", "Series Title", 20, 142)]
        [TestCase("Series Title - v20.Ch.143", "Series Title", 20, 143)]
        [TestCase("Series - v16.Ch.231", "Series", 16, 231)]
        [TestCase("[Group] Series Title Vol.108 Ch.1120 [Digital]", "Series Title", 108, 1120)]
        [TestCase("Series_Title_v17_c100[MT].zip", "Series Title", 17, 100)]
        [TestCase("[dmntsf.net] Series Title - Digital Colored Comics Vol. 20 Ch. 177 - 30 Chapter vs 81 Title.cbz", "Series Title", 20, 177)]
        public void should_parse_high_chapter_as_absolute(string postTitle, string title, int volumeNumber, int absoluteChapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.AbsoluteChapterNumbers.Should().HaveCount(1);
            result.VolumeNumbers.Should().Equal(volumeNumber);
            result.AbsoluteChapterNumbers.First().Should().Be(absoluteChapterNumber);
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("SeriesTitle_v06 Ch.100.5[Omake]", "SeriesTitle", 6, 100)]
        [TestCase("Action-Comic_v10 Ch.150.5[Omake]", "Action-Comic", 10, 150)]
        [TestCase("Horror_Tales v13-Ch.200.5[Extra]", "Horror Tales", 13, 200)]
        public void should_parse_high_0_5_decimal_as_absolute_special(string postTitle, string title, int volumeNumber, int absoluteChapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.AbsoluteChapterNumbers.Should().HaveCount(1);
            result.VolumeNumbers.Should().Equal(volumeNumber);
            result.AbsoluteChapterNumbers.First().Should().Be(absoluteChapterNumber + 0.5m);
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
            result.Special.Should().BeTrue();
        }

        [TestCase("SeriesTitle_v06 Ch.100.2", "SeriesTitle", 6, 100, 2)]
        [TestCase("Action-Comic_v10 Ch.150.2", "Action-Comic", 10, 150, 2)]
        [TestCase("Horror_Tales v13-Ch.200.1", "Horror Tales", 13, 200, 1)]
        [TestCase("Thrilled.Chase_v16_Ch.175.4", "Thrilled Chase", 16, 175, 4)]
        [TestCase("Space_Opera_v18-Ch.105.2", "Space Opera", 18, 105, 2)]
        public void should_parse_high_decimal_as_absolute_chapter_part(string postTitle, string title, int volumeNumber, int absoluteChapterNumber, int fraction)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.AbsoluteChapterNumbers.Should().HaveCount(1);
            result.VolumeNumbers.Should().Equal(volumeNumber);
            result.AbsoluteChapterNumbers.First().Should().Be(absoluteChapterNumber);
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
            result.IsChapterPart.Should().BeTrue();
            result.ChapterPart.Should().Be(fraction);
        }
    }
}
