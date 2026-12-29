using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class VolumeParserFixture : CoreTest
    {
        [TestCase("30.Series.Volume.04.ScanSD-DIMENSION", "30 Series", 4)]
        [TestCase("Ocularr.and.Series.V02.ScanHD-DIMENSION", "Ocularr and Series", 2)]
        [TestCase("The.Series.US.V03.720p-DIMENSION", "The Series US", 3)]
        [TestCase(@"Series.of.Ocularr.V03.ScanHD.Retail-CLUE\REWARD", "Series of Ocularr", 3)]
        [TestCase("Series Time V02 ScanHD Scan-CRON", "Series Time", 2)]
        [TestCase("Series.2021.V04.iNTERNAL.RetailSD-VCDVaULT", "Series 2021", 4)]
        [TestCase("Series Five 0 V01 ScanHD Digital", "Series Five 0", 1)]
        [TestCase("30 Series V03 720p Digital", "30 Series", 3)]
        [TestCase("The Series Volume 4 ScanSD Digital", "The Series", 4)]
        [TestCase("Series Volume 1 ScanHD Digital", "Series", 1)]
        [TestCase("The Series Volume4 ScanSD Digital", "The Series", 4)]
        [TestCase("Series V 01 ScanHD Digital", "Series", 1)]
        [TestCase("Series Confidential   Volume 3", "Series Confidential", 3)]
        [TestCase("Series.V01.ScanHD.Digital-NTb", "Series", 1)]
        [TestCase("Series.Makes.It.Right.V02.ScanHD-NOGRP", "Series Makes It Right", 2)]
        [TestCase("Series.Volume3.VOSTFR.ScanSD-NOTAG", "Series", 3)]
        [TestCase("Series.Volume.1.VFQ.ScanSD-ACC-ROLLED", "Series", 1)]
        [TestCase("Series Title - Volume 1 (1970) Scan", "Series Title", 1)]
        [TestCase("SeriesTitle.V03.ScanSD.Digital-RTN", "SeriesTitle", 3)]
        [TestCase("Series.Title.V01.ScanSD.Retail-HiSD", "Series Title", 1)]
        [TestCase("Series.Volume.3.ScanSD-NOTAG", "Series", 3)]
        [TestCase("Series.Volume.3.ScanSD-NOTAG", "Series", 3)]
        [TestCase("Series No More V01 2023 ScanFHD Digital-ZR-", "Series No More", 1)]
        [TestCase("[hchcsen] Series Title 00 V01 [Retail ScanFHD] (Alternate Title 00 Volume 1)", "Series Title 00", 1)]
        [TestCase("[HorribleRips] Series Title 00 Volume 1 [ScanFHD]", "Series Title 00", 1)]
        [TestCase("[Zoombie] Series 100: Bucket List V01 [Digital][CBZ][ScanFHD]", "Series 100: Bucket List", 1)]
        [TestCase("[GROUP] Series: Title (2023) (Volume 1) [Retail] [ScanFHD] (serie) (Batch)", "Series: Title (2023)", 1)]
        [TestCase("[GROUP] Series: Title (2023) (Volume 1) [Retail] [ScanFHD] (serie) (Batch)", "Series: Title (2023)", 1)]
        [TestCase("Seriesless (2016/V01/Digital/ScanFHD)", "Seriesless", 1)]
        [TestCase("Series (1994) - Volume 10", "Series (1994)", 10)]
        [TestCase("Series V01 ScanFHD Digital", "Series", 1)]
        [TestCase("Series V01 ScanUHD Digital", "Series", 1)]
        [TestCase("[Judas] Series E (Series J) (Volume 04) [Retail ScanFHD] (Batch)", "Series E (Series J)", 4)]
        [TestCase("1234 [Volume 3] [Digital] [ScanFHD]", "1234", 3)]

        // Japanese native volume markers (巻 = volume, 第XX巻 = volume XX)
        [TestCase("シリーズタイトル 第108巻", "シリーズタイトル", 108)]
        [TestCase("シリーズタイトル 34巻", "シリーズタイトル", 34)]
        [TestCase("[RAW] 系列标题 第29巻", "系列标题", 29)]

        // Korean native volume markers (권 = volume)
        [TestCase("시리즈 제목 108권", "시리즈 제목", 108)]
        [TestCase("시리즈 제목 14권", "시리즈 제목", 14)]
        [TestCase("시리즈 제목 3권", "시리즈 제목", 3)]

        // Chinese native volume markers (卷 = volume, 册 = volume)
        [TestCase("系列标题 第108卷", "系列标题", 108)]
        [TestCase("系列标题 卷34", "系列标题", 34)]
        [TestCase("系列标题 第72册", "系列标题", 72)]
        [TestCase("系列 第3集 (Digital)", "系列", 3)]
        [TestCase("作品 第2回戦 第3巻", "作品 第2回戦", 3)]

        // Thai native volume markers (เล่ม = volume)
        [TestCase("ชื่อซีรีส์ เล่ม 108", "ชื่อซีรีส์", 108)]
        [TestCase("ชื่อซีรีส์ เล่มที่ 72", "ชื่อซีรีส์", 72)]

        // Russian native volume markers (Том = volume)
        [TestCase("Название серии Том 108", "Название серии", 108)]
        [TestCase("Название серии Тома 72", "Название серии", 72)]
        [TestCase("Yen.Press.-.Series.Title.Vol.13.Comic.2025.Retail.Comic.eBook-BitBook", "Series Title", 13)]
        [TestCase("Dark.Horse-Series.Title.Vol.39.2018.Hybrid.Comic.eBook-BitBook", "Series Title", 39)]
        [TestCase("Digital.Manga.Inc.-.Series.Title.Vol.01.2014.Retail.Comic.EPUB.eBook-BitBook", "Series Title", 1)]
        [TestCase("Series-Title.Vol.01.2020.Retail.Comic.eBook-BitBook", "Series-Title", 1)]
        [TestCase("VIZ.Media.Series.Title.Vol.05.2021.HYBRiD.MANGA.eBook-PNLS", "Series Title", 5)]
        [TestCase("VIZ.Media.-.Series.Title.Vol.21.2026.HYBRID.MANGA.eBook-21A1", "Series Title", 21)]
        [TestCase("Kodansha.USA.Series.Title.Vol.01.2012.Retail.MANGA.eBook-XYZ", "Series Title", 1)]
        [TestCase("Marvel.Series.Title.Vol.01.2006.Retail.Comic.eBook-BitBook", "Marvel Series Title", 1)]
        [TestCase("DC.Comics.Series.Title.Vol.01.2016.Retail.Comic.eBook-BitBook", "DC Comics Series Title", 1)]
        [TestCase("Marvel.Comics.Series.Title.Vol.01.2019.Retail.Comic.eBook-BitBook", "Marvel Comics Series Title", 1)]
        [TestCase("Dark.Horse.Series.Title.Vol.01.2012.Retail.Comic.eBook-BitBook", "Dark Horse Series Title", 1)]
        [TestCase("The.Series-Title.Vol.01.2020.Retail.Comic.eBook-BitBook", "The Series-Title", 1)]
        [TestCase("Series.Title-Other.Series.Vol.01.2020.Retail.Comic.eBook-BitBook", "Series Title-Other Series", 1)]
        [TestCase("SeriesTitle_v41__2022___Digital___XRA-Empire_", "SeriesTitle", 41)]
        [TestCase("Series Title v12 (2025) (Digital) (LuCaZ) (cbz)", "Series Title", 12)]
        [TestCase("13DL.APP-Series Title v01.rar", "Series Title", 1)]
        [TestCase("DLRAW.APP_Series Title v01.rar", "Series Title", 1)]
        [TestCase("[Group] Series Title Vol. 01 (Digital)", "Series Title", 1)]
        [TestCase("Series x Title Band 13 (2024) (German) (Digital)", "Series x Title", 13)]
        [TestCase("Series x Title Bd. 13 (Digital)", "Series x Title", 13)]
        [TestCase("Series Title Tomo 72 (Digital)", "Series Title", 72)]
        [TestCase("Series.Title.Bd.17.2025.German.DL.Retail.Comic.eBook-ScanGroup", "Series Title", 17)]
        [TestCase("VIZ.Media.Series.Title.Vol.30.2025.Retail.eBook", "Series Title", 30)]
        [TestCase("[Series Title] v13", "Series Title", 13)]
        [TestCase("[xPearse] Series Title Volume 1 [English] [Manga] [Volume Scans]", "Series Title", 1)]
        [TestCase("Series Title 100 v02 (2019) (Digital) (Shizu).cbz", "Series Title 100", 2)]
        [TestCase("SERIESTITLE_Vol.4_-_Volume_Title_6_v2_[SugoiSugoi].rar", "SERIESTITLE", 4)]
        [TestCase("シリーズタイトル300年、シリーズタイトル 1巻", "シリーズタイトル300年、シリーズタイトル", 1)]
        [TestCase("Series_Title_Tome_2", "Series Title", 2)]
        [TestCase("Series Title's T3 - Volume Title, l'autre titre (Latch & Vast)", "Series Title's", 3)]
        [TestCase("The Series Title v11 - Volume Title Vol.1 [MDKM] (Basket & Reedwork)", "The Series Title", 11)]
        [TestCase("Series Title 2019 - Volume 1.pdf", "Series Title 2019", 1)]
        [TestCase("Series Title 2019 - Tome 1.cbz", "Series Title 2019", 1)]
        [TestCase("Series Title - 13-Chapter Title v01 (2017) (Digital) (Uasaha).cbz", "Series Title - 13-Chapter Title", 1)]
        [TestCase("Series Title 1 v01 (2021) (Digital) (danke-Empire) (F).cbz", "Series Title 1", 1)]
        [TestCase("Series Title - Chapter Title's 1 ROUND! v01 (2020) (Digital) (danke-Empire) (F).cbz", "Series Title - Chapter Title's 1 ROUND!", 1)]
        [TestCase("Series Title 80,000 v01 (2019) (Digital) (danke-Empire).cbz", "Series Title 80,000", 1)]
        [TestCase("Series Title - Episode 1 - Chapter Title v01 (2-in-1 Edition) (2012) (Digital SD) (Ushi) (Spreads Joined).cbz", "Series Title - Episode 1 - Chapter Title", 1)]
        [TestCase("Series Title's - Part 1 - Chapter Title v01 (2014) (Digital) (BlackManta-Empire).cbz", "Series Title's - Part 1 - Chapter Title", 1)]
        [TestCase("Series Title - Part 01 v01 (2021) (Digital) (Ushi).cbz", "Series Title - Part 01", 1)]
        [TestCase("Series Title v09 - Volume Title Part 1 (2008) (Digital) (Lovag-Empire).cbz", "Series Title", 9)]
        [TestCase("Series No. 3 v01 (2021) (Digital) (1r0n) (f).cbz", "Series No  3", 1)]
        [TestCase("Series No. 47 v01 (2021) (Digital) (1r0n) (f2).cbz", "Series No  47", 1)]
        [TestCase("Some Manga v01 (2015) (Digital) (Mr. Kimiko-c1fi7).cbz", "Some Manga", 1)]
        [TestCase("Series Title - Vol 1 - Not Vol but Volumetric", "Series Title", 1)]
        [TestCase("Series Title Vol-1 (Ch 01-08)", "Series Title", 1)]
        [TestCase("[SugoiSugoi]_SERIESTITLE_Vol.2_-_Volume_The_Title_5_[ENG].rar", "SERIESTITLE", 2)]
        [TestCase("Series Title, v01 (2000) [TokyoPop] [Manga-Sketchbook]", "Series Title,", 1)]
        [TestCase("Series Title - Full Color Edition v02 [Uasaha] (Yen Press)", "Series Title", 2)]
        [TestCase("Series Title 6권 2021년 10월호", "Series Title", 6)]
        [TestCase("시리즈 제목! 2년 후 1권", "시리즈 제목! 2년 후", 1)]
        [TestCase("Series-a-(Title)-Grand Vol 01", "Series-a-(Title)-Grand", 1)]
        [TestCase("Series-a-(Title)-Grand (Digital) Vol 01", "Series-a-(Title)-Grand", 1)]
        [TestCase("The Series Title 31 Vol. 1.cbz", "The Series Title 31", 1)]
        [TestCase("Series Title Vol 01 Volume Title (2005) (Digital).cbr", "Series Title", 1)]
        [TestCase("Series Title v1 - Volume Title´s Title (2012) (Digital) (1920) (Kingpin-Empire)", "Series Title", 1)]
        [TestCase("Series Title 2010 Vol. 1 Volume Title", "Series Title 2010", 1)]
        [TestCase("シリーズタイトル 12巻(完)", "シリーズタイトル", 12)]
        [TestCase("시리즈 제목 12권(완)", "시리즈 제목", 12)]
        [TestCase("シリーズタイトル 34巻【完】", "シリーズタイトル", 34)]
        [TestCase("시리즈 제목 4권(完)", "시리즈 제목", 4)]
        [TestCase("Annual Stories v01", "Annual Stories", 1)]
        [TestCase("Series Volume Stories v12", "Series Volume Stories", 12)]
        [TestCase("Series Title v01 (2014) (Digital) (Group)", "Series Title", 1)]
        [TestCase("Series Title v01", "Series Title", 1)]
        [TestCase("Series2Title v01", "Series2Title", 1)]
        [TestCase("Series Title v03 (Digital)", "Series Title", 3)]
        [TestCase("Series Title v19 - 365 Volume Title (2018) (Digital) (RedRain).cbz", "Series Title", 19)]
        [TestCase("Series Title - A Volume Title v01 - 1926-1939 (2013) (Digital) (XRA-Empire).cbz", "Series Title - A Volume Title", 1)]
        [TestCase("Series Title v01 - 104th Volume Title", "Series Title", 1)]
        [TestCase("(一般コミック) [森太郎] シリーズタイトル 第09巻", "シリーズタイトル", 9)]
        [TestCase("(成年コミック) [作者] タイトル 第01巻", "タイトル", 1)]
        [TestCase("Bd Fr-Series-Title-t6", "Series-Title", 6)]
        [TestCase("Series Title v01 Uncensored", "Series Title", 1)]
        [TestCase("Series_Title_Episode_3_-_Chapter_Title_v01.cbz", "Series Title Episode 3 - Chapter Title", 1)]
        [TestCase("Series Title - T22 Vol 714 dans Titre", "Series Title", 22)]
        [TestCase("Series Title - T22 - Vol 714 dans Titre", "Series Title", 22)]
        [TestCase("Series Title T50 - Titre de R", "Series Title", 50)]
        [TestCase("Series Vol. 01 (1 of 3) (2020) (digital)", "Series", 1)]
        [TestCase("Series Title450 v01", "Series Title450", 1)]
        [TestCase("Series v01 - (1 of 3)", "Series", 1)]
        [TestCase("Series T100 v02", "Series T100", 2)]
        [TestCase("Series Title T110", "Series Title", 110)]
        [TestCase("シリーズタイトル第09巻", "シリーズタイトル", 9)]
        [TestCase("シリーズタイトル　第09巻", "シリーズタイトル", 9)]
        [TestCase("Series Title 100b v01", "Series Title 100b", 1)]
        [TestCase("Series Title 100b (2024) v01.cbz", "Series Title 100b (2024)", 1)]
        [TestCase("Series 2b - Title v01", "Series 2b - Title", 1)]
        [TestCase("Series 2b 3巻", "Series 2b", 3)]
        [TestCase("Series Title Vol. 01 - Volume Title Q (2013) (digital)", "Series Title", 1)]
        [TestCase("Series.No.3.v01.cbz", "Series No 3", 1)]
        [TestCase("VIZ.Media.Series.No.3.Vol.01.2021.MANGA.eBook-PNLS", "Series No 3", 1)]
        [TestCase("VIZ.Media.Series.No.3.Vol_01.2021.MANGA.eBook-PNLS", "Series No 3", 1)]
        [TestCase("VIZ.Media.Series.No.3.C-Annex.Vol.01.MANGA.eBook-PNLS", "Series No 3 C-Annex", 1)]
        [TestCase("Series No. 3 C-Annex v01 (2024) (Digital)", "Series No  3 C-Annex", 1)]
        [TestCase("Series Title ½ v01 (2003) (Digital)", "Series Title ½", 1)]
        [TestCase("Series Title Vol. 20 - Volume Title (2014) (Digital TPB) (Nahga-Empire)", "Series Title", 20)]
        [TestCase("The_Series_Title_Vol._01_-_Volume_Title_(2012)_(digital)_(Minutemen-PhD)", "The Series Title", 1)]
        [TestCase("bonfire シリーズ・タイトル 第01巻 [Alternate Title vol 01]", "bonfire シリーズ・タイトル", 1)]
        [TestCase("●特装版●シリーズタイトル 第01巻 [Alternate Title vol 01]", "●特装版●シリーズタイトル", 1)]
        [TestCase("기존 제목 제1권", "기존 제목", 1)]
        [TestCase("시리즈 제목 제12권 (완결)", "시리즈 제목", 12)]
        [TestCase("작품 제01권", "작품", 1)]
        [TestCase("기존 제목 제 1 권", "기존 제목", 1)]
        [TestCase("作品 第 1 巻", "作品", 1)]
        [TestCase("作品 第 1 卷", "作品", 1)]
        [TestCase("系列标题第1卷", "系列标题", 1)]
        [TestCase("SERIESTITLE1권", "SERIESTITLE", 1)]
        [TestCase("테스트소설1권", "테스트소설", 1)]
        [TestCase("作品1巻", "作品", 1)]
        [TestCase("作品1卷", "作品", 1)]
        [TestCase("[완결] 시리즈 제목 01권", "시리즈 제목", 1)]
        [TestCase("[Group] 작품 01권", "작품", 1)]
        [TestCase("[Group] 作品 01巻", "作品", 1)]
        [TestCase("[Group] 作品 01卷", "作品", 1)]
        [TestCase("SERIESTITLE (1권) (완결)", "SERIESTITLE", 1)]
        [TestCase("SERIESTITLE (1巻)", "SERIESTITLE", 1)]
        [TestCase("SERIESTITLE (1卷)", "SERIESTITLE", 1)]
        [TestCase("SERIESTITLE (Vol. 1)", "SERIESTITLE", 1)]
        [TestCase("SERIESTITLE (Band 1)", "SERIESTITLE", 1)]
        [TestCase("「시리즈, 제목」 01권.v2", "「시리즈, 제목」", 1)]
        [TestCase("作品 01巻.v2", "作品", 1)]
        [TestCase("시리즈 제목 시즌2-1", "시리즈 제목 시즌2", 1)]
        [TestCase("시리즈 제목 시즌2-1권", "시리즈 제목 시즌2", 1)]
        [TestCase("시리즈 제목 시즌 2-1권", "시리즈 제목 시즌 2", 1)]
        [TestCase("시리즈 제목 01권", "시리즈 제목", 1)]
        [TestCase("시리즈 제목1권", "시리즈 제목", 1)]
        [TestCase("100話つづくシリーズタイトル Vol. 01 (Digital)", "100話つづくシリーズタイトル", 1)]
        [TestCase("3巻目の作品 Vol. 02", "3巻目の作品", 2)]
        [TestCase("シリーズタイトル13-15巻", "シリーズタイトル13", 15)]
        [TestCase("[20190304][一般コミック][山本タロウ] シリーズタイトル 1 [ステップコミックスDIGITAL][AVIF][DL版] - MangaRoo", "シリーズタイトル", 1)]
        [TestCase("[20201104][一般コミック][山本タロウ] シリーズタイトル 9 [ステップコミックスDIGITAL][AVIF][DL版] - MangaRoo", "シリーズタイトル", 9)]
        [TestCase("[20210104][一般コミック][山本タロウ] シリーズタイトル 10 [ステップコミックスDIGITAL][AVIF][DL版] - MangaRoo", "シリーズタイトル", 10)]
        [TestCase("[20230104][一般コミック][山本タロウ] シリーズタイトル 13 [ステップコミックスDIGITAL][AVIF][DL版][FIXED] - MangaRoo", "シリーズタイトル", 13)]
        [TestCase("[20240404][一般コミック][山本タロウ] シリーズタイトル 17 [ステップコミックスDIGITAL][UPSCALED][AVIF][DL版] - MangaRoo", "シリーズタイトル", 17)]
        [TestCase("(一般コミック) [山本タロウ] シリーズタイトル 5 [DL版]", "シリーズタイトル", 5)]
        [TestCase("[一般コミック][山本タロウ] シリーズタイトル 5", "シリーズタイトル", 5)]
        [TestCase("シリーズタイトル 5 [電子版]", "シリーズタイトル", 5)]
        [TestCase("(一般コミック) [山本タロウ] シリーズタイトル 5", "シリーズタイトル", 5)]
        [TestCase("シリーズタイトル Vol. 10 [DL版]", "シリーズタイトル", 10)]
        [TestCase("シリーズタイトル Vol.  10 [DL版]", "シリーズタイトル", 10)]
        [TestCase("Series Title Vol.02", "Series Title", 2)]
        public void should_parse_full_volume_release(string postTitle, string title, int volume)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.VolumeNumbers.Should().Equal(volume);
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeTrue();
        }

        [TestCase("シリーズタイトル 10", "シリーズタイトル", 10)]
        [TestCase("シリーズタイトル 第10話 [DL版]", "シリーズタイトル", 10)]
        public void should_not_parse_bare_number_as_volume_without_book_marker(string postTitle, string title, int absoluteChapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().Equal(absoluteChapterNumber);
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("Series Title Chapter 10 [電子版]", "Series Title")]
        [TestCase("Series Title Ch. 10 [DL版]", "Series Title")]
        [TestCase("Series Title #10 [DL版]", "Series Title")]
        [TestCase("Series Title Chapter  10 [電子版]", "Series Title")]
        [TestCase("Series Title Chapters 10 [DL版]", "Series Title")]
        [TestCase("Series Title Chapitre 10 [DL版]", "Series Title")]
        [TestCase("Series Title Issues 10 [電子版]", "Series Title")]
        public void should_not_parse_labelled_number_as_volume(string postTitle, string title)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.SeriesTitle.Should().Be(title);
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("Series Title 1 – 10 [DL版]")]
        [TestCase("Series Title 1 \u2212 10 [DL版]")]
        [TestCase("Series Title Chapter\u00A0 10 [DL版]")]
        [TestCase("Series Title ・ 10 [DL版]")]
        [TestCase("Series Title 1 -  10 [DL版]")]
        [TestCase("シリーズタイトル 1 〜 3 [DL版]")]
        public void should_not_parse_number_after_non_japanese_text_as_volume(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result?.FullVolume.Should().BeFalse();
            result?.VolumeNumbers.Should().NotEqual(new[] { 10 }).And.NotEqual(new[] { 3 });
        }

        [TestCase("Series Title (Omnibus Edition) v01 (Digital)", "Series Title", true)]
        [TestCase("Series Title Deluxe Edition v01", "Series Title", true)]
        [TestCase("Series Title (Perfect Edition) T01", "Series Title", true)]
        [TestCase("Series Title Vol. 1 (3-in-1 Edition) (Digital)", "Series Title", true)]
        [TestCase("Series Title - The Perfect Edition v01 (Digital)", "Series Title -", true)]
        [TestCase("Series Title - L'Intégrale T01", "Series Title -", true)]
        [TestCase("Series Title v01", "Series Title", false)]
        [TestCase("Series Title v01 (Box Set 1)", "Series Title", false)]
        [TestCase("Series Title v01 (Digital)", "Series Title", false)]
        [TestCase("Series Title Uncensored v01", "Series Title", false)]
        [TestCase("Series Title Full Contact Edition v01", "Series Title Full Contact Edition", false)]
        public void should_parse_collected_edition(string postTitle, string title, bool collected)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.SeriesTitle.Should().Be(title);
            result.VolumeNumbers.Should().Equal(1);
            result.CollectedEdition.Should().Be(collected);
        }

        [TestCase("Series Title - Digital Colored Comics v01 (2022) (Colored Council)", "Series Title", true)]
        [TestCase("Series Title (Official Colored) v01", "Series Title", true)]
        [TestCase("Series Title - Full Color Edition v01 (Digital)", "Series Title", true)]
        [TestCase("Series Title Full Color v01", "Series Title", true)]
        [TestCase("シリーズタイトル カラー版 第01巻", "シリーズタイトル", true)]
        [TestCase("The Colored Pencil v01", "The Colored Pencil", false)]
        [TestCase("Colorwise Series Title v01", "Colorwise Series Title", false)]
        [TestCase("Series Title v01 (Digital) (Colored Council)", "Series Title", false)]
        [TestCase("Series Title Full Color Selection v01 (2026) (Digital) (Stick)", "Series Title Full Color Selection", false)]
        [TestCase("シリーズタイトル セミカラー版 第01巻", "シリーズタイトル", true)]
        [TestCase("シリーズタイトル フルカラー版 第01巻", "シリーズタイトル", true)]
        [TestCase("Series_Title_Full_Color_v01", "Series Title", true)]
        [TestCase("Series Title Full Color Vol-01", "Series Title", true)]
        [TestCase("Series_Title_-_Digital_Colored_Comics_v01", "Series Title", true)]
        public void should_parse_colored_edition(string postTitle, string title, bool colored)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.SeriesTitle.Should().Be(title);
            result.VolumeNumbers.Should().Equal(1);
            result.ColoredEdition.Should().Be(colored);
        }

        [TestCase("Series Title v01 Full Color.cbz", true)]
        [TestCase("Series Title v01 (Full Color).cbz", true)]
        [TestCase("【Full Color】Series Title v01", true)]
        [TestCase("Series_Title_-_Digital_Colored_Comics_v01.cbz", true)]
        [TestCase("Series_Title_v01_Full__Color.cbz", true)]
        [TestCase("Series Title Full Color Selection v01.cbz", false)]
        [TestCase("Series Title v01.cbz", false)]
        public void should_detect_colored_edition(string title, bool colored)
        {
            Parser.Parser.IsColoredEdition(title).Should().Be(colored);
        }

        [TestCase("Series Title v01-08,071-097 (2020-2021) (Digital) (danke-repack+LuCaZ)", "Series Title", 1, 8, 71, 97)]
        [TestCase("Series Title v01-17 + 148-224 (2022-2026) (Digital) (1r0n)", "Series Title", 1, 17, 148, 224)]
        [TestCase("The Series Title's Volume Title. I'm Ready For. v01-02,014-028 (2025-2026) (Digital) (nao)", "The Series Title's Volume Title  I'm Ready For", 1, 2, 14, 28)]
        [TestCase("Series Title v01 + 010-011 (Digital)", "Series Title", 1, 1, 10, 11)]
        [TestCase("Series Title v01-03 ＋ 020-025", "Series Title", 1, 3, 20, 25)]
        [TestCase("Series Title v01-03 + 020", "Series Title", 1, 3, 20, 20)]
        [TestCase("Series Title v100,1001 (Digital)", "Series Title", 100, 100, 1001, 1001)]
        [TestCase("Series Title v01, 1001", "Series Title", 1, 1, 1001, 1001)]
        [TestCase("Series Title's Garden 001-009 as v01-02 + 010-011 (Digital-Compilation) (Oak)", "Series Title's Garden", 1, 2, 10, 11)]
        [TestCase("Series Title 001-006 as v01 + 007-010 (Digital-Compilation) (Oak)", "Series Title", 1, 1, 7, 10)]
        [TestCase("(一般コミック)[森晴伸] シリーズタイトル 第19巻～第25巻 ＋ 第207話～第246話", "シリーズタイトル", 19, 25, 207, 246)]
        [TestCase("シリーズタイトル 第01-05巻 + 第040-045話", "シリーズタイトル", 1, 5, 40, 45)]
        [TestCase("作品 第1,2巻 第3話", "作品", 1, 2, 3, 3)]
        [TestCase("作品 第1-2巻 第3話", "作品", 1, 2, 3, 3)]
        [TestCase("作品 第01,02 卷 第 3话", "作品", 1, 2, 3, 3)]
        [TestCase("作品 第01,02卷 第 3话", "作品", 1, 2, 3, 3)]
        [TestCase("作品 第01,02卷 + 第3话", "作品", 1, 2, 3, 3)]
        [TestCase("작품 제01,02권 ＋ 제3화", "작품", 1, 2, 3, 3)]
        [TestCase("작품 제01,02권 (2020) + 제3화", "작품", 1, 2, 3, 3)]
        [TestCase("作品 第01,02卷 [第3话]", "作品", 1, 2, 3, 3)]
        [TestCase("作品 第01,02巻 (第3話)", "作品", 1, 2, 3, 3)]
        [TestCase("作品 第01,02巻 【第3話】", "作品", 1, 2, 3, 3)]
        [TestCase("작품 제01,02권 [제3화]", "작품", 1, 2, 3, 3)]
        [TestCase("作品 第1-2巻 (2020) [第3話]", "作品", 1, 2, 3, 3)]
        [TestCase("作品 第1,2巻 (2020) [第3話]", "作品", 1, 2, 3, 3)]
        [TestCase("作品 第1,2巻 （第3話）", "作品", 1, 2, 3, 3)]
        [TestCase("作品 第01,02卷 （第3话）", "作品", 1, 2, 3, 3)]
        public void should_parse_volume_pack_with_chapters(string postTitle, string title, int firstVolume, int lastVolume, int firstChapter, int lastChapter)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.SeriesTitle.Should().Be(title);
            result.VolumeNumbers.Should().Equal(Enumerable.Range(firstVolume, lastVolume - firstVolume + 1));
            result.PackChapterNumbers.Should().Equal(Enumerable.Range(firstChapter, lastChapter - firstChapter + 1).Select(c => (decimal)c));
            result.ChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeTrue();
        }

        [TestCase("Series Title v01 & v05")]
        [TestCase("Series Title v01-v03 & v05")]
        [TestCase("Series Title Vol. 1 & 2")]
        [TestCase("Series Title v01+v02")]
        [TestCase("Series Title Vol 1, 3, 5")]
        [TestCase("Series Title v01, 02")]
        [TestCase("Series Title v01-08 (2020-2021) (Digital)")]
        [TestCase("Series Title v01 + 001-1001 (Digital)")]
        [TestCase("Series Title v099,100,101 (Digital)")]
        [TestCase("Series Title v001,002")]
        public void should_not_parse_pack_chapters_for_volume_lists(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle).PackChapterNumbers.Should().BeEmpty();
        }

        [Test]
        public void should_expand_pack_chapter_range_ending_in_decimal()
        {
            var result = Parser.Parser.ParseTitle("The Series Title's Title - A Volume Title v01 + 005-007.6 (Digital-Compilation) (Oak)");

            result.VolumeNumbers.Should().Equal(1);
            result.PackChapterNumbers.Should().Equal(5m, 6m, 7m, 7.6m);
        }

        [Test]
        public void should_expand_pack_chapter_range_starting_with_decimal()
        {
            var result = Parser.Parser.ParseTitle("The Series Title's Title v01 + 005.5-007.6 (Digital-Compilation) (Oak)");

            result.PackChapterNumbers.Should().Equal(5.5m, 6m, 7m, 7.6m);
        }

        [Test]
        public void should_parse_single_chapter_pack_range()
        {
            Parser.Parser.ParseTitle("Series Title v01 + 020-020 (Digital)").PackChapterNumbers.Should().Equal(20m);
        }

        [TestCase("Series Title's Garden 001-009 as v01-02 (Digital-Compilation) (Oak)", "Series Title's Garden", new[] { 1, 2 })]
        [TestCase("Series Title 001-006 as v01 (Digital-Compilation) (Oak)", "Series Title", new[] { 1 })]
        public void should_strip_compiled_chapter_range_from_series_title(string postTitle, string title, int[] volumes)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.SeriesTitle.Should().Be(title);
            result.VolumeNumbers.Should().Equal(volumes);
        }

        [TestCase("Acropolis Series V05 EXTRAS RetailSD-RUNNER", "Acropolis Series", 5)]
        [TestCase("Punky Series V01 EXTRAS RetailSD-RUNNER", "Punky Series", 1)]
        [TestCase("Instant Series V03 EXTRAS RetailSD-OSiTV", "Instant Series", 3)]
        [TestCase("The.Series.V03.Extras.01.Deleted.Pages.ScanHD", "The Series", 3)]
        [TestCase("The.Series.V03.Extras.02.ScanHD", "The Series", 3)]
        public void should_parse_volume_extras(string postTitle, string title, int volume)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.VolumeNumbers.Should().Equal(volume);
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeTrue();
            result.IsVolumeExtra.Should().BeTrue();
        }

        [TestCase("Series.to.Me.V03.SUBPACK.RetailSD-REWARD", "Series to Me", 3)]
        [TestCase("The.Series.V02.SUBPACK.RetailSD-REWARD", "The Series", 2)]
        [TestCase("Series.V11.SUBPACK.RetailSD-REWARD", "Series", 11)]
        public void should_parse_volume_subpack(string postTitle, string title, int volume)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.VolumeNumbers.Should().Equal(volume);
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeTrue();
            result.IsVolumeExtra.Should().BeTrue();
        }

        [TestCase("The.Series.2016.V02.Part.1.ScanFHD.Digital-NTb", "The Series 2016", 2, 1)]
        [TestCase("The.Series.V07.Part.1.ScanFHD.Digital-NTb", "The Series", 7, 1)]
        [TestCase("The.Series.V06.P1.ScanFHD.Retail", "The Series", 6, 1)]
        [TestCase("[Group] Series Title V03 - Part 2 [Digital]", "Series Title", 3, 2)]
        [TestCase("[Group] Series Title V03 Part 2 [Digital]", "Series Title", 3, 2)]
        [TestCase("[Group] Series Title Vol.03 P2 [Digital]", "Series Title", 3, 2)]
        public void should_parse_partial_volume_release(string postTitle, string title, int volume, int volumePart)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.VolumeNumbers.Should().Equal(volume);
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
            result.IsPartialVolume.Should().BeTrue();
            result.VolumePart.Should().Be(volumePart);
        }

        [TestCase("The Series V01-05 Retail-REWARD-No Rars", "The Series", new[] { 1, 2, 3, 4, 5 })]
        [TestCase("Series.Title.V01-V09.ScanFHD.Digital-NTb", "Series Title", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 })]
        [TestCase("[Group] Series Title V01-04 (Digital) [Scan]", "Series Title", new[] { 1, 2, 3, 4 })]
        [TestCase("[Group] Series Title V01-V04 (Digital)", "Series Title", new[] { 1, 2, 3, 4 })]
        [TestCase("[Group] Series Title V01 V03 V04 [Digital]", "Series Title", new[] { 1, 3, 4 })]
        [TestCase("Series Title V01 - V07 Retail ScanFHD REPACK -SacReD", "Series Title", new[] { 1, 2, 3, 4, 5, 6, 7 })]
        [TestCase("Series Title Volume 01-07 Retail ScanFHD REPACK -SacReD", "Series Title", new[] { 1, 2, 3, 4, 5, 6, 7 })]
        [TestCase("Series Title Volume 01 - Volume 07 Retail ScanFHD REPACK -SacReD", "Series Title", new[] { 1, 2, 3, 4, 5, 6, 7 })]
        [TestCase("Series Title Complete Series V01 V04 (ScanFHD Retail)", "Series Title", new[] { 1, 2, 3, 4 })]
        [TestCase("Series Title V01 V04 (ScanFHD Retail)", "Series Title", new[] { 1, 2, 3, 4 })]
        [TestCase("Series Title V01 V02 V03 V04", "Series Title", new[] { 1, 2, 3, 4 })]
        [TestCase("Series Title V01 V03 V04", "Series Title", new[] { 1, 3, 4 })]
        [TestCase("Series Title V01 V04", "Series Title", new[] { 1, 2, 3, 4 })]

        // Japanese native multi-volume markers (第XX-YY巻 = volume XX-YY)
        [TestCase("シリーズタイトル 第1-10巻", "シリーズタイトル", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 })]
        [TestCase("シリーズタイトル 第1~34巻", "シリーズタイトル", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34 })]
        [TestCase("[Group] Series T01-03 (Digital)", "Series", new[] { 1, 2, 3 })]
        [TestCase("[Unpaid Ferryman] Series Title v01-11 (2021-2025) (Digital) (LuCaZ)", "Series Title", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 })]
        [TestCase("Series Title - The Other Series v01-03 (2014-2016) (Digital) (danke-Empire)", "Series Title - The Other Series", new[] { 1, 2, 3 })]
        [TestCase("Manga-Zip.APP-Series Title vol 01-07.rar", "Series Title", new[] { 1, 2, 3, 4, 5, 6, 7 })]
        [TestCase("Series Title v01, v12 (Digital) (LuCaZ)", "Series Title", new[] { 1, 12 })]
        [TestCase("[Group] Series Title Vol 1, 3, 5 (Digital)", "Series Title", new[] { 1, 3, 5 })]
        [TestCase("Series Title (v01-v05,v46,v64-66) (2003-2006) (Digital) (AnHeroGold-Empire)", "Series Title", new[] { 1, 2, 3, 4, 5, 46, 64, 65, 66 })]
        [TestCase("Series Title v01-03, v05 (Digital)", "Series Title", new[] { 1, 2, 3, 5 })]
        [TestCase("Series Title v01-03, 300dpi (Scan)", "Series Title", new[] { 1, 2, 3 })]
        [TestCase("Series Vol. 5-6", "Series", new[] { 5, 6 })]
        [TestCase("Series x Title Band 12-13 (Digital).cbz", "Series x Title", new[] { 12, 13 })]
        [TestCase("Series Title Tomo 71-72 (Digital).cbz", "Series Title", new[] { 71, 72 })]
        [TestCase("Series x Title Band 12-Band 13.cbz", "Series x Title", new[] { 12, 13 })]
        [TestCase("Series Title v01 – v05 (Digital)", "Series Title", new[] { 1, 2, 3, 4, 5 })]
        [TestCase("Series Title v01 to v05", "Series Title", new[] { 1, 2, 3, 4, 5 })]
        [TestCase("Series Title Vol. 1 to 13 (Digital) (1r0n)", "Series Title", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13 })]
        [TestCase("Series Title T01 à T05 (Digital) FRENCH", "Series Title", new[] { 1, 2, 3, 4, 5 })]
        [TestCase("Series Title Band 1 bis 3 (Digital) German", "Series Title", new[] { 1, 2, 3 })]
        [TestCase("Series Title Vol. 1 & 2", "Series Title", new[] { 1, 2 })]
        [TestCase("Series Title v01+v02", "Series Title", new[] { 1, 2 })]
        [TestCase("Series Title Volumes 1-13", "Series Title", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13 })]
        [TestCase("Series Title Bände 1-3", "Series Title", new[] { 1, 2, 3 })]
        [TestCase("Series Title Books 1-4", "Series Title", new[] { 1, 2, 3, 4 })]
        [TestCase("시리즈 제목 1-5권", "시리즈 제목", new[] { 1, 2, 3, 4, 5 })]
        [TestCase("系列标题 第1-5卷", "系列标题", new[] { 1, 2, 3, 4, 5 })]
        [TestCase("Series Title v01 & v05", "Series Title", new[] { 1, 5 })]
        [TestCase("Series Title v01 & v03 & v05", "Series Title", new[] { 1, 3, 5 })]
        [TestCase("Series Title v01-v03 & v05", "Series Title", new[] { 1, 2, 3, 5 })]
        [TestCase("Series Title v01-17 + 148-224 (2022-2026) (Digital) (1r0n)", "Series Title", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17 })]
        [TestCase("シリーズタイトル300年、シリーズタイトル 1-3巻", "シリーズタイトル300年、シリーズタイトル", new[] { 1, 2, 3 })]
        [TestCase("Series 2b Volumes 1-3", "Series 2b", new[] { 1, 2, 3 })]
        [TestCase("シリーズタイトル 第01-22巻 [Alternate Title vol 01-22]", "シリーズタイトル", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22 })]
        [TestCase("シリーズタイトル 第01-12巻 [Alternate no Title vol 01-12]", "シリーズタイトル", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 })]
        [TestCase("シリーズタイトル 第01-02巻 [Alternate Title Vol 01-02]", "シリーズタイトル", new[] { 1, 2 })]
        [TestCase("シリーズタイトル 第01‐03巻 [コミック][EPUB][DL版] - MangaEpub", "シリーズタイトル", new[] { 1, 2, 3 })]
        [TestCase("シリーズタイトル 第01-14、17巻 [Alternate Title vol 01-14、17]", "シリーズタイトル", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 17 })]
        [TestCase("シリーズタイトル!! 第01- 05巻 [Alternate Title!! vol 01-05]", "シリーズタイトル!!", new[] { 1, 2, 3, 4, 5 })]
        [TestCase("シリーズタイトル 第19巻～第25巻", "シリーズタイトル", new[] { 19, 20, 21, 22, 23, 24, 25 })]
        [TestCase("Series Title - Digital Colored Comics v01-11 (2022) (Colored Council)", "Series Title", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 })]
        [TestCase("Series Title v099,100,101 (Digital)", "Series Title", new[] { 99, 100, 101 })]
        [TestCase("Series Title v099,100", "Series Title", new[] { 99, 100 })]
        [TestCase("Series Title v098,100巻", "Series Title", new[] { 98, 100 })]
        [TestCase("Series Title v098,100 권", "Series Title", new[] { 98, 100 })]
        [TestCase("シリーズタイトル 第098,100卷 (2020)", "シリーズタイトル", new[] { 98, 100 })]
        [TestCase("シリーズタイトル 第098,100卷 (2020) [Digital]", "シリーズタイトル", new[] { 98, 100 })]
        [TestCase("Series Title v01,03,05 (Digital)", "Series Title", new[] { 1, 3, 5 })]
        [TestCase("Series Title v001,002", "Series Title", new[] { 1, 2 })]
        [TestCase("Series Title v098 & v100 (Digital)", "Series Title", new[] { 98, 100 })]
        [TestCase("シリーズタイトル 第098、100巻", "シリーズタイトル", new[] { 98, 100 })]
        [TestCase("シリーズタイトル 第098,100巻", "シリーズタイトル", new[] { 98, 100 })]
        [TestCase("シリーズタイトル 第098,100卷", "シリーズタイトル", new[] { 98, 100 })]
        [TestCase("シリーズタイトル 第098,100 巻", "シリーズタイトル", new[] { 98, 100 })]
        [TestCase("シリーズタイトル 第098、100卷", "シリーズタイトル", new[] { 98, 100 })]
        [TestCase("시리즈 제목 098,100권", "시리즈 제목", new[] { 98, 100 })]
        [TestCase("시리즈 제목 제98,100권", "시리즈 제목", new[] { 98, 100 })]
        [TestCase("Series Title v001 & v005 (Digital)", "Series Title", new[] { 1, 5 })]
        [TestCase("Series Title v001, v005 (Digital)", "Series Title", new[] { 1, 5 })]
        [TestCase("기존 제목 제1권～제3권", "기존 제목", new[] { 1, 2, 3 })]
        [TestCase("作品 第1卷～第3卷", "作品", new[] { 1, 2, 3 })]
        [TestCase("작품 제1권—제3권", "작품", new[] { 1, 2, 3 })]
        [TestCase("작품 제1권–제3권", "작품", new[] { 1, 2, 3 })]
        [TestCase("작품 제1 권-3 권", "작품", new[] { 1, 2, 3 })]
        [TestCase("作品 第1 巻-3 巻", "作品", new[] { 1, 2, 3 })]
        [TestCase("작품 1권-3권", "작품", new[] { 1, 2, 3 })]
        [TestCase("SERIESTITLE1권-3권", "SERIESTITLE", new[] { 1, 2, 3 })]
        [TestCase("시리즈 제목 1권-3권", "시리즈 제목", new[] { 1, 2, 3 })]
        [TestCase("시리즈 제목1권-3권", "시리즈 제목", new[] { 1, 2, 3 })]
        [TestCase("시리즈 제목 1 권-3 권", "시리즈 제목", new[] { 1, 2, 3 })]
        [TestCase("시리즈 제목 제 1권-3권", "시리즈 제목", new[] { 1, 2, 3 })]
        [TestCase("시리즈 제목 제1권-제 3권", "시리즈 제목", new[] { 1, 2, 3 })]
        [TestCase("作品 1巻-3巻", "作品", new[] { 1, 2, 3 })]
        [TestCase("作品 1卷-3卷", "作品", new[] { 1, 2, 3 })]
        [TestCase("시리즈 제목 1권~10권", "시리즈 제목", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 })]
        [TestCase("작품 01—03권", "작품", new[] { 1, 2, 3 })]
        [TestCase("作品 01—03巻", "作品", new[] { 1, 2, 3 })]
        [TestCase("시리즈 제목 (1~3권)", "시리즈 제목", new[] { 1, 2, 3 })]
        [TestCase("作品 (1~3巻)", "作品", new[] { 1, 2, 3 })]
        [TestCase("Series Vol. 1 - Vol. 3", "Series", new[] { 1, 2, 3 })]
        [TestCase("Series (v01-v03)", "Series", new[] { 1, 2, 3 })]
        [TestCase("Series Title Vol.01-03 C2C (Digital)", "Series Title", new[] { 1, 2, 3 })]
        [TestCase("[Group] Series Title V02 V01 (Digital)", "Series Title", new[] { 1, 2 })]
        public void should_parse_multi_volume_release(string postTitle, string title, int[] expectedVolumes)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeTrue();
            result.IsPartialVolume.Should().BeFalse();
            result.IsMultiVolume.Should().BeTrue();
            result.VolumeNumbers.Should().Equal(expectedVolumes);
        }

        [TestCase("30.Series.Volume.04.ScanSD-DIMENSION", 4)]
        [TestCase("Ocularr.and.Series.V02.ScanHD-DIMENSION", 2)]
        [TestCase("[Group] Series Title V02 [Digital]", 2)]
        [TestCase("[Group] Series Title 2 V01 [Digital]", 1)]
        public void should_not_be_multi_volume_for_a_single_volume_release(string postTitle, int volume)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.IsMultiVolume.Should().BeFalse();
            result.VolumeNumbers.Should().Equal(volume);
        }

        [Test]
        public void should_not_parse_volume_folders()
        {
            var result = Parser.Parser.ParseTitle("Volume 3");
            result.Should().BeNull();
        }

        [TestCase("Series Title (2021-2026) (Digital) (1r0n)")]
        [TestCase("Series Title {2021-2023} {Digital} {Tapas} {4str0}")]
        public void should_not_parse_publication_year_range_as_chapter(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle).Should().BeNull();
        }

        [Test]
        public void should_not_read_chapter_range_after_volume_as_volumes()
        {
            var result = Parser.Parser.ParseTitle("Series v01 (01-04) (Digital)");

            result.VolumeNumbers.Should().Equal(1);
        }
    }
}
