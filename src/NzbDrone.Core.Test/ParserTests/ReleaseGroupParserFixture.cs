using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class ReleaseGroupParserFixture : CoreTest
    {
        [TestCase("Series.Title.2009.v01.Ch.014.Retail.HD-LOL", "LOL")]
        [TestCase("Series Title 2009 v01 Ch.014 Retail HD LOL", null)]
        [TestCase("Series Title Vol.05 Scan SD RUNNER", null)]
        [TestCase("Series.Title.Vol.01.Scan.SD-RUNNER", "RUNNER")]
        [TestCase("Series.Title.2011.v12.Ch.002.Scan.SD-C4TV", "C4TV")]
        [TestCase("Series.Title.v03.Ch.115.Scan.SD-OSiTV", "OSiTV")]
        [TestCase("Series Title - v01.Ch.001 [Retail-SD]", null)]
        [TestCase("Series Title - v01.Ch.001 [Retail-HD]", null)]
        [TestCase("Series Title - v01.Ch.001 [Retail-FHD]", null)]
        [TestCase("Series.Title.v04.Ch.013.Digital.FHD-Cyphanix", "Cyphanix")]
        [TestCase("Series.Title.v02.Ch.001.Digital.HD.cbz", null)]
        [TestCase("Series Title v01.Ch.001 Chapter Name", null)]
        [TestCase("The Series Title - Chapter Title.cbz", null)]
        [TestCase("The Series Title v12.Ch.017 May 23, 2014.cbz", null)]
        [TestCase("Series Title v01 Ch.008 Retail SD ORENJI.cbz", null)]
        [TestCase("The Series Title v10.Ch.011 [rl].cbz", "rl")]
        [TestCase("[ www.Torrenting.com ] - Series.Title.v03.Ch.014.Scan.HD-DIMENSION", "DIMENSION")]
        [TestCase("Series.Title.v02.Ch.009.Scan.HD-2HD [rarbg.com]", "2HD")]
        [TestCase("7s-Series-v02.Ch.001-Retail.HD.cbz", null)]
        [TestCase("Series.Title.v09.Ch.013.Digital.HD-MeGusta-Pre", "MeGusta")]
        [TestCase("Series Title - v01.Ch.001 - Chapter Name [RlsGroup]", "RlsGroup")]
        [TestCase("Series Title v01 (Digital) (Fan Translation) (danke-Empire).cbz", "danke-Empire")]
        [TestCase("Series Title v01 (Digital) (Upscaled) (danke-Empire).cbz", "danke-Empire")]
        [TestCase("Series Title v01 (Digital) (Webtoon) (danke-Empire).cbz", "danke-Empire")]
        [TestCase("Series Title v01 Ch.001-002 Digital FHD monkee", null)]
        [TestCase("Series.Title.v01.Ch.005.The-Chapter.Digital-FHD.cbz", null)]
        [TestCase("Series.Title.v01.Ch.005.The-Chapter.Scan-FHD.cbz", null)]
        [TestCase("Series US (2010) v04 (Retail FHD)[TAoE]", "TAoE")]
        [TestCase("Series.v09.Ch.013.Retail.FHD.cbz", null)]
        [TestCase("SeriesTitle.v20.Ch.013.Retail.FHD.cbz", null)]
        [TestCase("SeriesTitle.v20.Ch.013.Retail.FHD-ROUGH [PublicHD]", "ROUGH")]
        [TestCase("SeriesTitle.v01.Ch.168.Retail.FHD-Erai-raws", "Erai-raws")]
        [TestCase("The.Good.Series.v05.Ch.003.Retail.FHD-Vyndros", "Vyndros")]
        [TestCase("[Tenrai-Sensei] Series Title [Retail][FHD]", "Tenrai-Sensei")]
        [TestCase("[Erai-raws] Series Title - Ch.0955 ~ Ch.1005 [FHD]", "Erai-raws")]
        [TestCase("[Exiled-Destiny] Series Title", "Exiled-Destiny")]
        [TestCase("Series.Title.v01.Ch.009.Digital.FHD-VARYG", "VARYG")]
        [TestCase("Series (1997) - v01.Ch.001-002 - Backup (Retail.FHD-TheSickle[TAoE])", "TAoE")]
        [TestCase("Series Title Vol.01 [Retail FHD] [Data Lass]", "Data Lass")]
        [TestCase("Series Title Vol.01 [Retail FHD] 24-bit [Data Lass]", "Data Lass")]
        [TestCase("Series Title Vol.01 [Retail FHD] 24-bit", null)]
        [TestCase("Series Title Vol.01 [Retail FHD]-DataLass", "DataLass")]
        [TestCase("Series Title Vol.01 Retail HD-ZR-", "ZR")]
        [TestCase("Series.Title.2009.Vol.01.Retail.FHD-D-Z0N3", "D-Z0N3")]
        [TestCase("Series Title Vol.01 MULTi Retail FHD -Báleygr", "Báleygr")]
        [TestCase("Series Title v01.Ch.001 VOSTFR Retail FHD -Hveðrungr", "Hveðrungr")]
        [TestCase("Series Title v01 c005", null)]
        [TestCase("Series.Title.v01.Ch.005.Retail.HD-GRP", "GRP")]
        [TestCase("Series Title - Other Series 001 (2024)", null)]
        [TestCase("Series.Title.v03.Retail.Comic.eBook-GER", null)]
        [TestCase("Series-Title-v01-c001[MD].zip", null)]

        // P2P manga
        [TestCase("Series Title v00-29 + 264-271 (2021-2026) (Digital) (1r0n)", "1r0n")]
        [TestCase("Series Title v01-04 + 036-043 (2025-2026) (Digital) (1r0n)", "1r0n")]
        [TestCase("Series Title 265 (2024) (Digital) (danke-Empire)", "danke-Empire")]
        [TestCase("[Unpaid Ferryman] Series Title: Alternate Title v01-31 (2022-2025) (Digital) (danke-Empire, Kaos, Rillant)", "danke-Empire, Kaos, Rillant")]
        [TestCase("[sandoe41] Series Title Vol. 01-20 (Digital) (DigitalSeriesFan + danke-Empire)", "DigitalSeriesFan + danke-Empire")]
        [TestCase("Series Title by Violin Chilly v02 - Volume Title (2025) (Digital) (Shan-Empire) (cbz)", "Shan-Empire")]

        // Scene manga patterns
        [TestCase("Yen.Press.-.Series.Title.Vol.14.Comic.Side.Stories.1.2025.Retail.Comic.eBook-BitBook", "BitBook")]
        [TestCase("Quarrystone.-.Series.Title.Special.One.Shot.No.01.2025.Hybrid.Comic.eBook-BitBook", "BitBook")]
        [TestCase("Image.Comics-Series.Title.Vol.02.Volume.Title.2022.Hybrid.Comic.eBook-BitBook", "BitBook")]
        [TestCase("The.Series.Title.and.The.Other.Series.T05.2025.FRENCH.HYBRiD.COMiC.CBZ.eBook-TONER", "TONER")]

        // Underscore-separated comic patterns
        [TestCase("Series_Title_004__2026___Digital___Zone-Empire_", "Zone-Empire")]
        [TestCase("Series_Title_s_Chapter_Title_v01__2026___digital___Name-Empire_", "Name-Empire")]
        [TestCase("Series_Title_Volume_One_02__of_04___2025___digital___Name_of_Group-Empire_", "Name_of_Group-Empire")]
        [TestCase("[20210104][一般コミック][山本タロウ] シリーズタイトル 10 [ステップコミックスDIGITAL][AVIF][DL版] - MangaRoo", "MangaRoo")]
        [TestCase("シリーズタイトル 第01‐03巻 [コミック][EPUB][DL版] - MangaEpub", "MangaEpub")]
        [TestCase("[LuCaZ] Series Title [Digital] - 069", "LuCaZ")]
        [TestCase("[LuCaZ] Series Title [Digital] - 202101041200", "LuCaZ")]
        [TestCase("Series Title {2021-2023} {Digital} {Tapas} {4str0}", "4str0")]
        [TestCase("A Series Title's Chapter Title Be Special {2021-2024} {Digital} {4str0}", "4str0")]
        [TestCase("4 Series Title {2015-2024} {Digital} {Cobalt + lord_ne + 4str0} [Completed]", "Cobalt + lord_ne + 4str0")]
        [TestCase("Series Title, Alternate-Title! v01 (2024) (Digital) (PRE) (LuCaZ)", "LuCaZ")]
        [TestCase("Series Title, Alternate-Title! v01 (2024) (Digital) (PRE2) (LuCaZ)", "LuCaZ")]
        [TestCase("Series Title v33 (2019) (PRE) (digital) (aKraa)", "aKraa")]
        [TestCase("[Dalte] Series Title (2019) (Digital) (Lezhin)", "Dalte")]
        [TestCase("[Dalte] Series Title, Alternate Title (2022) (Digital) (Lezhin)", "Dalte")]
        [TestCase("[Dalte] Series Title and Her 5 Chapter Title S1-2 (2019) (Digital) (Tapas) | Ongoing", "Dalte")]
        [TestCase("[Dalte] Series Title (2015) (Digital) (LINE Webtoon)", "Dalte")]
        [TestCase("Series Title 3 | Alternate Title III: Chapter Title 000-310 (2021-2023) (Digital) (INKR) (AntsyLich)", "AntsyLich")]
        [TestCase("Series Title & Alternate Title Ch1.1-4.2 [Comikey] [Pa1n]", "Pa1n")]
        [TestCase("Series Title - The Volume Title v01 (2013) (c2c) (Trite)", "Trite")]
        [TestCase("Series Title!! v01 (2025) (c2c) (Trite)", "Trite")]
        [TestCase("Series Title Golden v01-25 (c2c) (phillywilly-Empire + Trite)", "phillywilly-Empire + Trite")]
        [TestCase("Series Title v01-10 (c2c) (KickTheKitty + XRA-Empire + Trite)", "KickTheKitty + XRA-Empire + Trite")]
        [TestCase("20th Series Title (The Perfect Edition) v01 (2018) (c2c) (Trite).cbr", "Trite")]
        [TestCase("Series Title 003 (2014) (2 covers) (c2c) (Digi-Hybrid) (SBK-EMPIRE-HD)", "SBK-EMPIRE-HD")]
        [TestCase("Series Title 052 (c2c) (2008) (Minutemen-TheCouple)", "Minutemen-TheCouple")]
        [TestCase("Series_Title_028_(2006)_(c2c)_(TeamO-DCP).cbr", "TeamO-DCP")]
        [TestCase("The Series Title No. 263 Facsimile Edition 001 (2025) (c2c) (digital) (Name-Empire)", "Name-Empire")]
        public void should_parse_release_group(string title, string expected)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().Be(expected);
        }

        [TestCase("[Digital-Color] Title - 05 [ABCD1234]", "Digital-Color")]
        [TestCase("[20210104][一般コミック][山本タロウ] シリーズタイトル 10 [ステップコミックスDIGITAL][AVIF][DL版] - MangaRoo", "MangaRoo")]
        public void should_parse_subgroup_as_release_group(string title, string expected)
        {
            Parser.Parser.ParseTitle(title).ReleaseGroup.Should().Be(expected);
        }

        [TestCase("Series Title Magazine - July-August 2024")]
        [TestCase("Series Title Magazine Jul-Aug 2009 Double Issue (SteRipper)")]
        [TestCase("SERIES TITLE Magazine #001 Oct-Nov 1952 PDF")]
        [TestCase("Series Title Magazine - December 2023-January 2024 [Pdf] Italian")]
        [TestCase("Series Title Magazine Speciale - La Guida Facile a Windows - September-October 2024 [Pdf]")]
        [TestCase("Series Title Magazine - August 17 2024 [true-pdf]")]
        [TestCase("週刊シリーズタイトル 2026年35号（2026年7月29日発売号） [雑誌] [CBZ]")]
        [TestCase("シリーズタイトル 2026年10月号(2026年9月11日発売) [雑誌] [EPUB]")]
        public void should_not_parse_month_or_file_format_as_release_group(string title)
        {
            Parser.Parser.ParseTitle(title).ReleaseGroup.Should().BeNull();
        }

        [TestCase("A Series Title | 시리즈 제목 Season 1 - Season 2 (Ongoing) [Official] [Tapas]")]
        [TestCase("[MANGA Plus] Series Title (Alternate Title)")]
        [TestCase("[MANGA Plus] Series Title (Alternate Title) (Complete)")]
        public void should_not_parse_platform_as_release_group(string title)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().BeNull();
        }

        [TestCase("【一般コミック】シリーズタイトル vol 01-22")]
        [TestCase("[一般コミック][山本タロウ] シリーズタイトル 第10巻")]
        [TestCase("(一般コミック) [森太郎] シリーズタイトル 第09巻")]
        public void should_not_parse_category_as_release_group(string title)
        {
            Parser.Parser.ParseTitle(title).ReleaseGroup.Should().BeNull();
        }

        [TestCase("Series.Title.v01.Ch.001.Retail.FHD-Fight-BB.cbz", "Fight-BB")]
        [TestCase("Series Title (2021) Volume 1 (Retail FHD HEVC 10bit Tigole) [QxR]", "QxR")]
        [TestCase("Series Title (2021) Volume 1 (Retail FHD afm72) [QxR]", "QxR")]
        [TestCase("Series Title (2021) Volume 1 (Digital FHD Silence) [QxR]", "QxR")]
        [TestCase("Series Title (2020) Volume 1 (Digital FHD Ghost) [QxR]", "QxR")]
        [TestCase("Series Title (2020) Volume 1 (Digital FHD MONOLITH) [QxR]", "QxR")]
        [TestCase("The Series v08.Ch.009 Title.Retail.FHD-Qman[UTR]", "UTR")]
        [TestCase("The Series v03.Ch.007 Chapter [Retail FHD Joy]", "Joy")]
        [TestCase("The Series (2016) - v02.Ch.001 - Ch.Title (Digital FHD WebRip ImE)", "ImE")]
        [TestCase("The Series (2020) - v02.Ch.003 - Ch.Title(Digital FHD WebRip t3nzin)", "t3nzin")]
        [TestCase("[Sequential Time] Series Title [Retail][FHD][Batch]", "Sequential Time")]
        [TestCase("[Project Angel] Series Title [Retail SD]", "Project Angel")]
        [TestCase("[Hakata Ramen] Series Title - Volume 2 - Return of The Arc", "Hakata Ramen")]
        [TestCase("Series Title (2022) Vol.01 (Digital FHD - HONE)", "HONE")]
        [TestCase("Series Title (2021) Vol.01 (Retail FHD - HONE)", "HONE")]
        [TestCase("Series.Title.v01.Ch.009.Digital.FHD-VARYG (Series Title, Multi-Subs)", "VARYG")]
        [TestCase("Series.Title (2014) v09.Ch.010 (Retail FHD Vyndros)", "Vyndros")]
        [TestCase("Series Title v02.Ch.003 Digital FHD WebRip Releaser[SEV]", "SEV")]
        [TestCase("Series Title Volume 01 Retail FHD WebRip Releaser-SEV", "SEV")]
        [TestCase("Series Title - v01.Ch.006 - Title Retail FHD WebRip [SEV]", "SEV")]
        [TestCase("Series Title (2005) - v01.Ch.001 - A Hard Chapter (Retail FHD Garshasp).cbz", "Garshasp")]
        [TestCase("Series Title (2015) - v02.Ch.004 - Chapter (Retail FHD Kappa).cbz", "Kappa")]
        [TestCase("Series Title (2020) - v02.Ch.003 - A Long Arc (Retail FHD Kappa).cbz", "Kappa")]
        [TestCase("Series Title (2019) - v01.Ch.001 - Chapter 1 (Digital FHD Natty).cbz", "Natty")]
        [TestCase("Series Title (1999) - v03.Ch.001-002 - Chapter Name (Retail FHD RCVR).cbz", "RCVR")]
        [TestCase("Series Title (2021) - v01.Ch.002 - Here Goes Nothing (Digital FHD SAMPA).cbz", "SAMPA")]
        [TestCase("Series Title (2021) - v01.Ch.001 - Aftermath (Digital FHD YOGI).cbz", "YOGI")]
        [TestCase("Series Title (2012) - v01.Ch.001 - Chapter 1 (Retail FHD r00t).cbz", "r00t")]
        [TestCase("Series Title - v01.Ch.001 - Girls Gone Wild (Retail HD EDGE2020).cbz", "EDGE2020")]
        [TestCase("Series.Title.v01.Ch.002.Retail.FHD-E.N.D", "E.N.D")]
        [TestCase("Series Title (2016) Volume 1 (Retail FHD RZeroX) QxR", "QxR")]
        [TestCase("Series Title Vol.01 Retail FHD - KRaLiMaRKo", "KRaLiMaRKo")]
        [TestCase("Series Title Vol.01 Retail FHD - BluDragon", "BluDragon")]
        [TestCase("Series (2013) v01.Ch.001 (Retail FHD - DarQ)", "DarQ")]
        [TestCase("Series.Title.v08.Ch.003.Digital.HD.KCRT", "KCRT")]
        [TestCase("Series Title v02.Ch.005 Retail UHD-BEN THE MEN", "BEN THE MEN")]
        [TestCase("Series Title v02.Ch.005 Digital UHD-BEN THE MEN-xpost", "BEN THE MEN")]
        [TestCase("Series.v01.Ch.005.Retail.FHD-BEN.THE.MEN", "BEN.THE.MEN")]
        [TestCase("Series (2022) Vol.01 (Retail FHD - JBENT TAoE)", "TAoE")]
        [TestCase("Series (2005) v21.Ch.012 (Retail FHD - Goki TAoE)", "TAoE")]
        [TestCase("Series (2022) v03.Ch.012 (Retail FHD - Ainz)[TAoE]", "TAoE")]
        [TestCase("Series Things (2016) Vol.04 Part 1 (Retail FHD WebRip - AJJMIN) [TAoE]", "TAoE")]
        [TestCase("Series Title (2024) Vol.01 (Digital FHD WebRip Multi - ANONAZ)[TAoE]", "TAoE")]
        [TestCase("Series (2022) Vol.01 (Digital FHD WebRip - ArcX)[TAoE]", "TAoE")]
        [TestCase("Series - King of Arcs (2021) Vol.01 (Retail FHD WebRip - bccornfo) [TAoE]", "TAoE")]
        [TestCase("Welcome to Series (2022) Vol.04 (Retail FHD WebRip - DNU)[TAoE]", "TAoE")]
        [TestCase("Series Who (2005) Vol.01 (Retail FHD - DrainedDay)[TAoE]", "TAoE")]
        [TestCase("Series Down (2019) (Retail FHD WebRip - DUHiT)[TAoE]", "TAoE")]
        [TestCase("Series (2016) Vol.05 (Digital FHD WebRip - Erie) [TAoE]", "TAoE")]
        [TestCase("Common Series Effects (2025) Vol.01 (Retail FHD WebRip - Frys) [TAoE]", "TAoE")]
        [TestCase("Series Title (2025) Vol.01 (Retail UHD Hybrid - Goki)[TAoE]", "TAoE")]
        [TestCase("Series In Real Life (2019) Vol.01 REPACK (Retail FHD WebRip - HxD)[TAoE]", "TAoE")]
        [TestCase("Series Discovery (2017) Vol.02 (Retail FHD - jb2049) [TAoE]", "TAoE")]
        [TestCase("Series (2021) Vol.03 (Retail FHD WebRip English - JBENT)[TAoE]", "TAoE")]
        [TestCase("Series Super (2015) Vol.04 (Retail FHD - Nostradamus)[TAoE]", "TAoE")]
        [TestCase("Series (2019) Vol.02 (Retail FHD WebRip - r0b0t) [TAoE]", "TAoE")]
        [TestCase("Series v (1970) Vol.01 (Retail UHD Hybrid - Species180) [TAoE]", "TAoE")]
        [TestCase("Series (2024) Vol.02 (Retail FHD WebRip - TheSickle)[TAoE]", "TAoE")]
        [TestCase("Series (2016) Vol.05 Part 02 (Digital FHD WebRip - xtrem3x) [TAoE]", "TAoE")]
        [TestCase("Series (2013) Vol.01 (Retail FHD - WEM)[TAoE]", "TAoE")]
        [TestCase("The.Series.1989.Vol.00.Ch.065.Retail.FHD.WebRip.Goki.TAoE", "TAoE")]
        [TestCase("Series (2008) v05.Ch.001 (Retail FHD) - Vialle", "Vialle")]
        [TestCase("The Series (2023) v03.Ch.001 (Digital FHD WebRip) - Vialle.cbz", "Vialle")]
        [TestCase("The Series (2020) - v02.Ch.003 - Ch.Title(Retail FHD t3nzinFAKE)", null)]
        [TestCase("The Series (2023) v03.Ch.001 (Digital FHD WebRip) - VialleFAKE.cbz", null)]

        // P2P manga exception groups
        [TestCase("The Series Title - Chapter Title v01-12 (Digital-Compilation) (danke-Empire, Rillant, Aquila)", "danke-Empire, Rillant, Aquila")]
        [TestCase("Series Title's Chapter Title 001-035 as v01-06 (Digital-Compilation) (danke-Empire + Aquila) [Oak]", "Oak")]
        [TestCase("Series Title's 30s 001-069 as v01-16 + 70 (Digital) (danke-Empire + Aquila) [Oak]", "Oak")]
        [TestCase("Series Title v01-28 (2015-2025) (2-in-1 Edition) (Digital) (XRA9, danke-Empire, Rillant)", "XRA9, danke-Empire, Rillant")]
        public void should_parse_exception_release_group(string title, string expected)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().Be(expected);
        }

        [Test]
        public void should_not_include_extension_in_release_group()
        {
            const string path = @"C:\Test\Series.Title.2005.v01.Ch.001.Retail.FHD-archivist.cbz";

            Parser.Parser.ParsePath(path).ReleaseGroup.Should().Be("archivist");
        }

        [TestCase("Series.Title.v02.Ch.004.Retail.HD-SKGTV English", "SKGTV")]
        [TestCase("Series.Title.v02.Ch.004.Retail.HD-SKGTV_English", "SKGTV")]
        [TestCase("Series.Title.v02.Ch.004.Retail.HD-SKGTV.English", "SKGTV")]
        public void should_not_include_language_in_release_group(string title, string expected)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().Be(expected);
        }

        [TestCase("Series Title-san - Chapter 338")]
        [TestCase("Series Title-sama wa Other Series - Chapter 100")]
        [TestCase("Series Title-chan Wishes to Other Series! - Chapter 12")]
        [TestCase("Series Title-san wa, Other Series desu - Chapter 5")]
        [TestCase("Series Title-sama - Ch.100")]
        public void should_not_parse_title_honorific_as_release_group(string title)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().BeNull();
        }

        [TestCase("Series Title 21 - Ch.026 [en]")]
        [TestCase("Series Title-sama - Ch.100 [en]")]
        [TestCase("Series Title-sama - Ch.100 [ENG]")]
        public void should_not_parse_language_tag_as_release_group(string title)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().BeNull();
        }

        [Test]
        public void should_parse_trailing_bracketed_release_group()
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup("Series Title 21 - Ch.026 [Tritinia]").Should().Be("Tritinia");
        }

        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [Lantern scan]", "Lantern scan")]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [Pebble Moon Scans]", "Pebble Moon Scans")]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [Kite & Oak Scans]", "Kite & Oak Scans")]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [Willow.Scans]", "Willow.Scans")]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [Ember-Scans]", "Ember-Scans")]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [Digital Heron]", "Digital Heron")]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [Larkspur]", "Larkspur")]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [Quillmark]", "Quillmark")]
        public void should_parse_multi_word_trailing_bracketed_release_group(string title, string expected)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().Be(expected);
        }

        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [CAM]")]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [Scan SD]")]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [Retail FHD]")]
        [TestCase("Series Title - V01C01 - Chapter Title [Scan MQ]")]
        [TestCase("Series Title v01 [Digital HQ].cbz")]
        [TestCase("Series Title v01 [Digital Master].cbz")]
        [TestCase("Series Title - 01 [ScanFHD eng].cbz")]
        [TestCase("Series Title [Digital] [Chapter 00-139]")]
        [TestCase("Series Title [Digital] [Volume 01-05]")]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [www.examplecomics.net]")]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [examplecomics.to].cbz")]
        [TestCase("Series Title v01 [www.examplecomics.info].cbz")]
        [TestCase("Series Title [Volumes 01-41].cbz")]
        [TestCase("Series Title [Ch001-100].cbz")]
        [TestCase("Series Title v01 [Retail FullHD].cbz")]
        [TestCase("Series Title v01 [Retail Full HD].cbz")]
        [TestCase("Series Title v01 [Digital 2K].cbz")]
        [TestCase("Series Title v01 [Web Rip HD].cbz")]
        [TestCase("Series Title v01 [Camera Scan].cbz")]
        [TestCase("Series Title Magazine 2026 [No.32].cbz")]
        [TestCase("Series Title [001-100].cbz")]
        [TestCase("Series Title v01 [read.examplecomics.com].cbz")]
        [TestCase("Series Title v01 [EXAMPLERAW.APP].cbz")]
        [TestCase("Series Title v07 Ch.059.1 [HD SCANlation].cbz")]
        [TestCase("Series Title - V01C01 [Scan MQ Proper].cbz")]
        [TestCase("Series Title - V01C01 [Digital HQ REAL REPACK].cbz")]
        [TestCase("Series Title (01-04) (Kite Oak) (2017) [Digital-2100] [Manga FR]")]
        [TestCase("Series Title T21 [Manga Français]")]
        [TestCase("Series Title T21 [Manga Francais]")]
        [TestCase("Series Title T21 [Manga French]")]
        public void should_not_parse_trailing_quality_tags_as_release_group(string title)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().BeNull();
        }

        [TestCase("Series.Title.v02.Ch.004.Digital.HD-EVL-RP", "EVL")]
        [TestCase("Series.Title.v02.Ch.004.Digital.HD-EVL-RP-RP", "EVL")]
        [TestCase("Series.Title.v02.Ch.004.Digital.HD-EVL-Obfuscated", "EVL")]
        [TestCase("Series.Title.v04.Ch.004.Retail.HD-xHD-NZBgeek", "xHD")]
        [TestCase("Series.Title.v05.Ch.011.Scan.HD-DIMENSION-NZBgeek", "DIMENSION")]
        [TestCase("Series.Title.v04.Ch.004.Retail.HD-xHD-1", "xHD")]
        [TestCase("Series.Title.v05.Ch.011.Scan.HD-DIMENSION-1", "DIMENSION")]
        [TestCase("manga.title.v40.Ch.011.retail.hd-w4f-sample.cbz", "w4f")]
        [TestCase("The.Series.2017.v05.Ch.002.Retail.FHD-EVL-Scrambled", "EVL")]
        [TestCase("Series.v01.Ch.008.Retail.HD-NTb-postbot", "NTb")]
        [TestCase("Series.v01.Ch.008.Retail.HD-NTb-xpost", "NTb")]
        [TestCase("Series.Title.v08.Ch.005.Digital.FHD-NTb-Rakuv", "NTb")]
        [TestCase("The.Series.v30.Ch.001.Digital.FHD-QOQ-Rakuv02", "QOQ")]
        [TestCase("Lie.To.Series.v01.Ch.013.Retail.HD-SiNNERS-Rakuvfinhel", "SiNNERS")]
        [TestCase("Who.is.Ocularr.v01.Ch.001.Scan.HD-aAF-RakuvUS-Obfuscated", "aAF")]
        [TestCase("Deadly.Series.v01.Ch.010.Retail.FHD-NTG-WhiteRev", "NTG")]
        [TestCase("The.Ocularr.Series.v09.Ch.012.Retail.FHD-CasStudio-BUYMORE", "CasStudio")]
        [TestCase("2.Tired.Series.v02.Ch.024.Retail.FHD-CasStudio-AsRequested", "CasStudio")]
        [TestCase("Series.v04.Ch.011.Retail.FHD-NTb-AlternativeToRequested", "NTb")]
        [TestCase("Series.v16.Ch.004.Retail.FHD-NTb-GEROV", "NTb")]
        [TestCase("Series.and.Title.v10.Ch.006.Retail.FHD-NTb-Z0iDS3N", "NTb")]
        [TestCase("Absolute.Series.v02.Ch.006.Scan.SD-MaG-Chamele0n", "MaG")]
        [TestCase("The.Series.Title.v08.Ch.008.Retail.FHD-ROVERS-4P", "ROVERS")]
        [TestCase("Series.Title.v01.Ch.002.Retail.HD-REWARD-4Planet", "REWARD")]
        [TestCase("Series.v01.Ch.001.Retail.FHD-DON-AlteZachen", "DON")]
        [TestCase("Series.Title.v04.Ch.006.Chapter.Name.Digital.HD-HarrHD-RePACKPOST", "HarrHD")]
        public void should_not_include_repost_in_release_group(string title, string expected)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().Be(expected);
        }

        [TestCase("[FFF] Series Title!! - v01.Ch.011 - Chapter Title", "FFF")]
        [TestCase("[HorribleSubs] Series Title!! - v01.Ch.012 - Chapter Title!!", "HorribleSubs")]
        [TestCase("[Sequential-Koi] Series Title - v01.Ch.006 - Chapter Title", "Sequential-Koi")]
        [TestCase("[Sequential-Koi] Series Title - v01.Ch.007 - A High-Grade Chapter", "Sequential-Koi")]
        [TestCase("[Sequential-Koi] Series Title 2 - Ch.001 [ScanHD][28D54E2C]", "Sequential-Koi")]
        [TestCase("[danke-Empire] Series Title - Ch.264 (Retail HD)", "danke-Empire")]
        [TestCase("[LuCaZ] Series Title - Ch.069 (Digital FHD)", "LuCaZ")]
        [TestCase("[SeriesDex] Series Title - Ch.100 (WebRip FHD)", "SeriesDex")]
        [TestCase("[Aquila] Series Title Ch.148 [Hybrid HD][043EA407]", "Aquila")]
        public void should_parse_sequential_release_groups(string title, string expected)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().Be(expected);
        }

        [TestCase("Terrible.Sequential.Title.Ch.001.Scan.HD-iKaos [v3] [6AFFEF6B]")]
        public void should_not_parse_sequential_hash_as_release_group(string title)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().BeNull();
        }

        [TestCase("Some Series (1979) - v02.Ch.010 - Chapter-Shaped Mystery [Retail SD]")]
        [TestCase("Some Series (1979) - v02.Ch.010 - Chapter-Shaped Mystery [Scan HD]")]
        [TestCase("Some Series (1979) - v02.Ch.010 - Chapter-Shaped Mystery [Digital FHD]")]
        public void should_not_parse_chapter_title_as_release_group(string title)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().BeNull();
        }

        [TestCase("[20210104][一般コミック][山本タロウ] シリーズタイトル 10 [ステップコミックスDIGITAL][AVIF][DL版]")]
        [TestCase("Series Title - [02x01] - Scan.cbz")]
        [TestCase("Series Title [DL版] - 20210104")]
        [TestCase("Series Title [DL版] - 6AFFEF6B")]
        [TestCase("Series Title [DL版] - v3")]
        public void should_not_parse_bracketed_prefix_or_suffix_as_release_group(string title)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().BeNull();
        }
    }
}
