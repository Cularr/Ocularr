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
        [TestCase("Dark.Gathering.2011.v12.Ch.002.Scan.SD-C4TV", "C4TV")]
        [TestCase("Edens.Zero.v03.Ch.115.Scan.SD-OSiTV", "OSiTV")]
        [TestCase("Series Title - v01.Ch.001 [Retail-SD]", null)]
        [TestCase("Series Title - v01.Ch.001 [Retail-HD]", null)]
        [TestCase("Series Title - v01.Ch.001 [Retail-FHD]", null)]
        [TestCase("Kagurabachi.v04.Ch.013.Digital.FHD-Cyphanix", "Cyphanix")]
        [TestCase("Series.Title.v02.Ch.001.Digital.HD.cbz", null)]
        [TestCase("Series Title v01.Ch.001 Chapter Name", null)]
        [TestCase("The Series Title - Thomas Piketty.cbz", null)]
        [TestCase("The Series Title v12.Ch.017 May 23, 2014.cbz", null)]
        [TestCase("Blue Lock v01 Ch.008 Retail SD ORENJI.cbz", null)]
        [TestCase("The Series Title v10.Ch.011 [rl].cbz", "rl")]
        [TestCase("[ www.Torrenting.com ] - Dandadan.v03.Ch.014.Scan.HD-DIMENSION", "DIMENSION")]
        [TestCase("Series.Title.v02.Ch.009.Scan.HD-2HD [rarbg.com]", "2HD")]
        [TestCase("7s-Series-v02.Ch.001-Retail.HD.cbz", null)]
        [TestCase("Jujutsu.Kaisen.v09.Ch.013.Digital.HD-MeGusta-Pre", "MeGusta")]
        [TestCase("Series Title - v01.Ch.001 - Chapter Name [RlsGroup]", "RlsGroup")]
        [TestCase("Dragon Ball v01 (Digital) (Fan Translation) (danke-Empire).cbz", "danke-Empire")]
        [TestCase("Dragon Ball v01 (Digital) (Upscaled) (danke-Empire).cbz", "danke-Empire")]
        [TestCase("Dragon Ball v01 (Digital) (Webtoon) (danke-Empire).cbz", "danke-Empire")]
        [TestCase("Blue Lock v01 Ch.001-002 Digital FHD monkee", null)]
        [TestCase("Frieren.v01.Ch.005.The-Chapter.Digital-FHD.cbz", null)]
        [TestCase("Frieren.v01.Ch.005.The-Chapter.Scan-FHD.cbz", null)]
        [TestCase("Series US (2010) v04 (Retail FHD)[TAoE]", "TAoE")]
        [TestCase("Series.v09.Ch.013.Retail.FHD.cbz", null)]
        [TestCase("SeriesTitle.v20.Ch.013.Retail.FHD.cbz", null)]
        [TestCase("SeriesTitle.v20.Ch.013.Retail.FHD-ROUGH [PublicHD]", "ROUGH")]
        [TestCase("SeriesTitle.v01.Ch.168.Retail.FHD-Erai-raws", "Erai-raws")]
        [TestCase("The.Good.Series.v05.Ch.003.Retail.FHD-Vyndros", "Vyndros")]
        [TestCase("[Tenrai-Sensei] Series Title [Retail][FHD]", "Tenrai-Sensei")]
        [TestCase("[Erai-raws] Series Title - Ch.0955 ~ Ch.1005 [FHD]", "Erai-raws")]
        [TestCase("[Exiled-Destiny] Series Title", "Exiled-Destiny")]
        [TestCase("Jujutsu.Kaisen.v01.Ch.009.Digital.FHD-VARYG", "VARYG")]
        [TestCase("Series (1997) - v01.Ch.001-002 - Backup (Retail.FHD-TheSickle[TAoE])", "TAoE")]
        [TestCase("Series Title Vol.01 [Retail FHD] [Data Lass]", null)]
        [TestCase("Series Title Vol.01 [Retail FHD]-DataLass", "DataLass")]
        [TestCase("Series Title Vol.01 Retail HD-ZR-", "ZR")]
        [TestCase("Series.Name.2009.Vol.01.Retail.FHD-D-Z0N3", "D-Z0N3")]
        [TestCase("Series Title Vol.01 MULTi Retail FHD -Báleygr", "Báleygr")]
        [TestCase("Series Title v01.Ch.001 VOSTFR Retail FHD -Hveðrungr", "Hveðrungr")]
        [TestCase("Spider-Man v01 c005", null)]
        [TestCase("Spider-Man.v01.Ch.005.Retail.HD-GRP", "GRP")]
        [TestCase("X-Men - Days of Future Past 001 (2024)", null)]
        [TestCase("Series.Title.v03.Retail.Comic.eBook-GER", null)]
        [TestCase("VanDread-v01-c001[MD].zip", null)]

        // P2P manga
        [TestCase("Jujutsu Kaisen v00-29 + 264-271 (2021-2026) (Digital) (1r0n)", "1r0n")]
        [TestCase("Astro Baby v01-04 + 036-043 (2025-2026) (Digital) (1r0n)", "1r0n")]
        [TestCase("Blue Lock 265 (2024) (Digital) (danke-Empire)", "danke-Empire")]
        [TestCase("[Unpaid Ferryman] Gamaran: Shura v01-31 (2022-2025) (Digital) (danke-Empire, Kaos, Rillant)", "danke-Empire, Kaos, Rillant")]
        [TestCase("[sandoe41] Monster Musume Vol. 01-20 (Digital) (DigitalSeriesFan + danke-Empire)", "DigitalSeriesFan + danke-Empire")]
        [TestCase("Ultimate X-Men by Peach Momoko v02 - Children Of The Atom (2025) (Digital) (Shan-Empire) (cbz)", "Shan-Empire")]

        // Scene manga patterns
        [TestCase("Yen.Press.-.Solo.Leveling.Vol.14.Comic.Side.Stories.1.2025.Retail.Comic.eBook-BitBook", "BitBook")]
        [TestCase("Dynamite.-.Gargoyles.Winter.Special.One.Shot.No.01.2025.Hybrid.Comic.eBook-BitBook", "BitBook")]
        [TestCase("Image.Comics-Excellence.Vol.02.The.Present.Tense.2022.Hybrid.Comic.eBook-BitBook", "BitBook")]
        [TestCase("The.One.Hand.and.The.Six.Fingers.T05.2025.FRENCH.HYBRiD.COMiC.CBZ.eBook-TONER", "TONER")]

        // Underscore-separated comic patterns
        [TestCase("Capes_004__2026___Digital___Zone-Empire_", "Zone-Empire")]
        [TestCase("Doom_s_Division_v01__2026___digital___Marika-Empire_", "Marika-Empire")]
        [TestCase("Synthetics_Volume_One_02__of_04___2025___digital___Son_of_Ultron-Empire_", "Son_of_Ultron-Empire")]
        [TestCase("[20210104][一般コミック][藤本タツキ] チェンソーマン 10 [ジャンプコミックスDIGITAL][AVIF][DL版] - MangaRoo", "MangaRoo")]
        [TestCase("ジャイアントお嬢様 第01‐03巻 [コミック][EPUB][DL版] - MangaEpub", "MangaEpub")]
        [TestCase("[LuCaZ] Goblin Slayer [Digital] - 069", "LuCaZ")]
        [TestCase("[LuCaZ] Goblin Slayer [Digital] - 202101041200", "LuCaZ")]
        [TestCase("Solo Leveling {2021-2023} {Digital} {Tapas} {4str0}", "4str0")]
        [TestCase("A Returner's Magic Should Be Special {2021-2024} {Digital} {4str0}", "4str0")]
        [TestCase("4 Cut Hero {2015-2024} {Digital} {Cobalt + lord_ne + 4str0} [Completed]", "Cobalt + lord_ne + 4str0")]
        [TestCase("Spoil Me Plzzz, Hinamori-san! v01 (2024) (Digital) (PRE) (LuCaZ)", "LuCaZ")]
        [TestCase("Spoil Me Plzzz, Hinamori-san! v01 (2024) (Digital) (PRE2) (LuCaZ)", "LuCaZ")]
        [TestCase("Food Wars Shokugeki no Soma v33 (2019) (PRE) (digital) (aKraa)", "aKraa")]
        [TestCase("[Dalte] Deathwish Covenant (2019) (Digital) (Lezhin)", "Dalte")]
        [TestCase("[Dalte] Farewell, My First Love (2022) (Digital) (Lezhin)", "Dalte")]
        [TestCase("[Dalte] Charlotte and Her 5 Disciples S1-2 (2019) (Digital) (Tapas) | Ongoing", "Dalte")]
        [TestCase("[Dalte] Coffin Jackson (2015) (Digital) (LINE Webtoon)", "Dalte")]
        [TestCase("Soul Land 3 | Soul Land III: Legend of the Dragon King 000-310 (2021-2023) (Digital) (INKR) (AntsyLich)", "AntsyLich")]
        [TestCase("Asahina Wakaba & Her Chubby-Chubby Boyfriend Ch1.1-4.2 [Comikey] [Pa1n]", "Pa1n")]
        [TestCase("Mobile Suit Gundam - The Origin v01 (2013) (c2c) (Trite)", "Trite")]
        [TestCase("Stop!! Hibari-kun v01 (2025) (c2c) (Trite)", "Trite")]
        [TestCase("Mobile Suit Gundam Thunderbolt v01-25 (c2c) (phillywilly-Empire + Trite)", "phillywilly-Empire + Trite")]
        [TestCase("Master Keaton v01-10 (c2c) (KickTheKitty + XRA-Empire + Trite)", "KickTheKitty + XRA-Empire + Trite")]
        [TestCase("20th Century Boys (The Perfect Edition) v01 (2018) (c2c) (Trite).cbr", "Trite")]
        [TestCase("Hulk 003 (2014) (2 covers) (c2c) (Digi-Hybrid) (SBK-EMPIRE-HD)", "SBK-EMPIRE-HD")]
        [TestCase("Invincible 052 (c2c) (2008) (Minutemen-TheCouple)", "Minutemen-TheCouple")]
        [TestCase("Futurama_Comics_028_(2006)_(c2c)_(TeamO-DCP).cbr", "TeamO-DCP")]
        [TestCase("The Amazing Spider-Man No. 263 Facsimile Edition 001 (2025) (c2c) (digital) (Marika-Empire)", "Marika-Empire")]
        public void should_parse_release_group(string title, string expected)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().Be(expected);
        }

        [TestCase("[Digital-Color] Title - 05 [ABCD1234]", "Digital-Color")]
        [TestCase("[20210104][一般コミック][藤本タツキ] チェンソーマン 10 [ジャンプコミックスDIGITAL][AVIF][DL版] - MangaRoo", "MangaRoo")]
        public void should_parse_subgroup_as_release_group(string title, string expected)
        {
            Parser.Parser.ParseTitle(title).ReleaseGroup.Should().Be(expected);
        }

        [TestCase("Artixxx Magazine Europe - July-August 2024")]
        [TestCase("Playboy Magazine Jul-Aug 2009 Double Issue (SteRipper)")]
        [TestCase("MAD Magazine #001 Oct-Nov 1952 PDF")]
        [TestCase("Gatto Magazine - December 2023-January 2024 [Pdf] Italian")]
        [TestCase("Win Magazine Speciale - La Guida Facile a Windows - September-October 2024 [Pdf]")]
        [TestCase("New Scientist Magazine - August 17 2024 [true-pdf]")]
        [TestCase("週刊少年サンデー 2026年35号（2026年7月29日発売号） [雑誌] [CBZ]")]
        [TestCase("ゲッサン 2026年10月号(2026年9月11日発売) [雑誌] [EPUB]")]
        public void should_not_parse_month_or_file_format_as_release_group(string title)
        {
            Parser.Parser.ParseTitle(title).ReleaseGroup.Should().BeNull();
        }

        [TestCase("My Daddy Hid His Power | 아빠가 힘을 숨김 Season 1 - Season 2 (Ongoing) [Official] [Tapas]")]
        [TestCase("[MANGA Plus] Blue Flag (Ao no Flag)")]
        [TestCase("[MANGA Plus] Summertime Rendering (Summer Time Render) (Complete)")]
        public void should_not_parse_platform_as_release_group(string title)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().BeNull();
        }

        [TestCase("【一般コミック】チェンソーマン vol 01-22")]
        [TestCase("[一般コミック][藤本タツキ] チェンソーマン 第10巻")]
        [TestCase("(一般コミック) [奥浩哉] いぬやしき 第09巻")]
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
        [TestCase("[Project Angel] Sequential Series [Retail SD]", "Project Angel")]
        [TestCase("[Hakata Ramen] Series Title - Volume 2 - Return of The Arc", "Hakata Ramen")]
        [TestCase("Series Title (2022) Vol.01 (Digital FHD - HONE)", "HONE")]
        [TestCase("Series Title (2021) Vol.01 (Retail FHD - HONE)", "HONE")]
        [TestCase("Jujutsu.Kaisen.v01.Ch.009.Digital.FHD-VARYG (Blue Lock, Multi-Subs)", "VARYG")]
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
        [TestCase("Series Soup (2024) Vol.01 (Digital FHD WebRip Multi - ANONAZ)[TAoE]", "TAoE")]
        [TestCase("Series (2022) Vol.01 (Digital FHD WebRip - ArcX)[TAoE]", "TAoE")]
        [TestCase("Series - King of Arcs (2021) Vol.01 (Retail FHD WebRip - bccornfo) [TAoE]", "TAoE")]
        [TestCase("Welcome to Series (2022) Vol.04 (Retail FHD WebRip - DNU)[TAoE]", "TAoE")]
        [TestCase("Series Who (2005) Vol.01 (Retail FHD - DrainedDay)[TAoE]", "TAoE")]
        [TestCase("Series Down (2019) (Retail FHD WebRip - DUHiT)[TAoE]", "TAoE")]
        [TestCase("Series (2016) Vol.05 (Digital FHD WebRip - Erie) [TAoE]", "TAoE")]
        [TestCase("Common Series Effects (2025) Vol.01 (Retail FHD WebRip - Frys) [TAoE]", "TAoE")]
        [TestCase("Undead Unluck (2025) Vol.01 (Retail UHD Hybrid - Goki)[TAoE]", "TAoE")]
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
        [TestCase("Old Knight in the Frontier - Bard Roehn v01-12 (Digital-Compilation) (danke-Empire, Rillant, Aquila)", "danke-Empire, Rillant, Aquila")]
        [TestCase("Hiragi-san's House of Vampires 001-035 as v01-06 (Digital-Compilation) (danke-Empire + Aquila) [Oak]", "Oak")]
        [TestCase("Chillin' in My 30s after Getting Fired 001-069 as v01-16 + 70 (Digital) (danke-Empire + Aquila) [Oak]", "Oak")]
        [TestCase("Yowamushi Pedal v01-28 (2015-2025) (2-in-1 Edition) (Digital) (XRA9, danke-Empire, Rillant)", "XRA9, danke-Empire, Rillant")]
        public void should_parse_exception_release_group(string title, string expected)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().Be(expected);
        }

        [Test]
        public void should_not_include_extension_in_release_group()
        {
            const string path = @"C:\Test\Jujutsu.Kaisen.2005.v01.Ch.001.Retail.FHD-archivist.cbz";

            Parser.Parser.ParsePath(path).ReleaseGroup.Should().Be("archivist");
        }

        [TestCase("Series.Title.v02.Ch.004.Retail.HD-SKGTV English", "SKGTV")]
        [TestCase("Series.Title.v02.Ch.004.Retail.HD-SKGTV_English", "SKGTV")]
        [TestCase("Series.Title.v02.Ch.004.Retail.HD-SKGTV.English", "SKGTV")]
        public void should_not_include_language_in_release_group(string title, string expected)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().Be(expected);
        }

        [TestCase("Kase-san - Chapter 338")]
        [TestCase("Kaguya-sama wa Kokurasetai - Chapter 100")]
        [TestCase("Uzaki-chan Wants to Hang Out! - Chapter 12")]
        [TestCase("Komi-san wa, Komyushou desu - Chapter 5")]
        [TestCase("Kaguya-sama - Ch.100")]
        public void should_not_parse_title_honorific_as_release_group(string title)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().BeNull();
        }

        [TestCase("Eyeshield 21 - Ch.026 [en]")]
        [TestCase("Kaguya-sama - Ch.100 [en]")]
        [TestCase("Kaguya-sama - Ch.100 [ENG]")]
        public void should_not_parse_language_tag_as_release_group(string title)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().BeNull();
        }

        [Test]
        public void should_parse_trailing_bracketed_release_group()
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup("Eyeshield 21 - Ch.026 [Tritinia]").Should().Be("Tritinia");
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
        [TestCase("[danke-Empire] Blue Lock - Ch.264 (Retail HD)", "danke-Empire")]
        [TestCase("[LuCaZ] Goblin Slayer - Ch.069 (Digital FHD)", "LuCaZ")]
        [TestCase("[SeriesDex] Gachiakuta - Ch.100 (WebRip FHD)", "SeriesDex")]
        [TestCase("[Aquila] Dandadan Ch.148 [Hybrid HD][043EA407]", "Aquila")]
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

        [TestCase("[20210104][一般コミック][藤本タツキ] チェンソーマン 10 [ジャンプコミックスDIGITAL][AVIF][DL版]")]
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
