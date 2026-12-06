using System.Globalization;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class LanguageParserFixture : CoreTest
    {
        [TestCase("Series Title v01-04 + 036-043 (2025-2026) (Digital) (1r0n)")]
        [TestCase("Series Title v00-29 + 264-271 (2021-2026) (Digital) (1r0n)")]
        [TestCase("Series Title 265 (2024) (Digital) (danke-Empire)")]
        [TestCase("Series_Title_004__2026___Digital___Zone-Empire_")]
        [TestCase("SERIES TITLE SEASON ONE")]
        [TestCase("SERIES-TITLE - TWO CHAPTER TITLES SERIESTITLE")]
        [TestCase("Series Title 656 [SeriesStream & Binktopia].zip")]
        [TestCase("Meadow.Comics.-.Series.Title.Book.One.Wax.2021.Retail.Comic.eBook-BitBook")]
        [TestCase("Image.Comics-Series.Title.Vol.02.Volume.Title.2022.Hybrid.Comic.eBook-BitBook")]
        [TestCase("The Series Title - Chapter Title v01-12 (Digital-Compilation) (danke-Empire, Rillant, Aquila)")]
        [TestCase("Series Title's Chapter Title 001-035 as v01-06 (Digital-Compilation) (danke-Empire + Aquila) [Oak]")]
        [TestCase("The Series Title's Chapter Title 001-028 (Digital) (Aquila)")]
        [TestCase("(Partial) Weekly K Series Chapter Updates - Week 09 2026 (Digital) (The K-Team)")]
        [TestCase("Series Title by Violin Chilly v02 - Volume Title (2025) (Digital) (Shan-Empire) (cbz)")]
        [TestCase("Series_Title_Volume_One_02__of_04___2025___digital___Name_of_Group-Empire_")]
        [TestCase("Series_Title_s_Chapter_Title_v01__2026___digital___Name-Empire_")]
        [TestCase("[0002/4678] - \"37C - Complete [Digital Series Guild][Scans].pdf\"")]
        public void should_parse_language_unknown(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Unknown);
        }

        [TestCase(null)]
        [TestCase("")]
        public void should_parse_unknown_language_without_title(string title)
        {
            LanguageParser.ParseLanguages(title).Should().Equal(Language.Unknown);
        }

        [TestCase("Yen.Press.-.Series.Title.Vol.03.Series.2026.Retail.Comic.eBook-BitBook")]
        [TestCase("Yen.Press.-.Series.Title.Vol.14.Comic.Side.Stories.1.2025.Retail.Comic.eBook-BitBook")]
        [TestCase("Yen.Press.-.Series.Title.Vol.06.2026.Retail.Comic.eBook-BitBook")]
        [TestCase("[ScanGroup] Series Title Vol.14 Ch.001-020 [English] [Digital] [Retail]")]
        [TestCase("Series Title v01 (2015) (Digital) (LuCaZ) [English]")]
        [TestCase("Series Title Vol.34 Ch.139 (2021) (English) (Retail) (Digital)")]
        [TestCase("Series Title Vol.03 (2024) (English) (Digital) (danke-Empire)")]
        [TestCase("Series Title Vol. 15 English eBook")]
        [TestCase("Series_Title_005__Legacy_465__-_Chapter_Title__2026___2_covers___digital___English___Salem-Empire_")]
        [TestCase("Series Title - The Volume Title (2008) (Digital) (English) (Fanatical-Empire)")]
        [TestCase("[GroupName] Series Title Vol.72 Ch.700 (ENG) [Retail]")]
        public void should_parse_language_english(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.English);
        }

        [TestCase("Series Title v01-04 (2025-2026) (Omnibus Edition) (Digital) (1r0n, Ushi)")]
        [TestCase("Series Title - Alternate Title v01-23 (2015-2026) (Digital) (danke-Empire, Ushi)")]
        [TestCase("Series Title v01-11 (2024-2026) (Omnibus Edition) (Digital) (LuCaZ, Rillant)")]
        [TestCase("Series Title for Three v01 [Reedquill Recordings] [Stick & Oak]")]
        [TestCase("Series Title 265 (2024) (Digital) (danke-Empire)")]
        [TestCase("Series Title's Chapter Title 001-035 as v01-06 (Digital-Compilation) (danke-Empire + Aquila) [Oak]")]
        [TestCase("Series Title in Russian v01-09.5 [Stick]")]
        [TestCase("Series Title? | Alternate Title v01-05 (2024-2026) (Digital) (1r0n, Ushi)")]
        [TestCase("Series, Title! | Alternate, Title! v01-12 (2021-2026) (Digital) (1r0n, Ushi)")]
        [TestCase("SERIES TITLE！ 001 (2026) (Digital) (Rillant)")]
        public void should_parse_english_for_english_release_group(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle).Languages.Should().Equal(Language.English);
        }

        [TestCase("シリーズタイトル 第01-13巻 / Alternate Title (2020-2022) (JPN) (Digital) (danke-Empire)", "Japanese")]
        [TestCase("シリーズタイトル☆☆シリーズタイトル-V 第01-07巻 / Series-Title! Alternate-Title-V (2016-2019) (JPN) (Digital) (LuCaZ)", "Japanese")]
        [TestCase("シリーズタイトル 第13巻 (Digital) (LuCaZ)", "Unknown")]
        [TestCase("Series Title wa Other ni Title v03 (Digital) (SomeGroup)", "Unknown")]
        [TestCase("Series to Title v01 (Digital) (SomeGroup)", "Unknown")]
        [TestCase("Other Series v01 (Digital) (SomeGroup)", "Unknown")]
        [TestCase("猫 v01 (Digital) (LuCaZ)", "Unknown")]
        [TestCase("ﾈｺ v01 (Digital) (LuCaZ)", "Unknown")]
        [TestCase("고양이 v01 (Digital) (LuCaZ)", "Unknown")]
        [TestCase("𠮷 v01 (Digital) (LuCaZ)", "Unknown")]
        [TestCase("ㇰ v01 (Digital) (LuCaZ)", "Unknown")]
        [TestCase("𛀀 v01 (Digital) (LuCaZ)", "Unknown")]
        [TestCase("ꥠ v01 (Digital) (LuCaZ)", "Unknown")]
        [TestCase("ힰ v01 (Digital) (LuCaZ)", "Unknown")]
        [TestCase("ﾡ v01 (Digital) (LuCaZ)", "Unknown")]
        [TestCase("ＡＢＣ v01 (Digital) (LuCaZ)", "Unknown")]
        [TestCase("(一般コミック) [Author] Example v01 (Digital) (LuCaZ)", "Unknown")]
        [TestCase("Series Title v01 (Digital) (danke-Empire) (German)", "German")]
        public void should_not_parse_english_from_release_group_when_language_is_known_or_group_unknown(string postTitle, string language)
        {
            Parser.Parser.ParseTitle(postTitle).Languages.Should().Equal(Language.All.Single(l => l.Name == language));
        }

        [TestCase("Series Title [es] - 012", "Spanish")]
        [TestCase("Series Title [es] - 012 - Chapter Title", "Spanish")]
        [TestCase("Series Title (pt-br) - 012 - Chapter Title", "Portuguese (Brazil)")]
        public void should_parse_language_tag_after_series_title(string postTitle, string language)
        {
            Parser.Parser.ParseTitle(postTitle).Languages.Should().Equal(Language.All.Single(l => l.Name == language));
        }

        [TestCase("シリーズタイトル？ 第01-03巻 [Alternate Title? vol 01-03]")]
        [TestCase("Series Title！ シリーズ☆タイトル コミックアンソロジー 第01-03巻 [Series Title! Comic Anthology vol 01-03]")]
        [TestCase("シリーズタイトル。 第01-09巻 [Alternate Title vol 01-09]")]
        [TestCase("Series Title！ シリーズ☆タイトル コミックアンソロジー 第01-03巻 [Series Title! Comic Anthology vol 01‐03]")]
        public void should_not_parse_language_from_romanized_title_after_japanese_volume(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle).Languages.Should().Equal(Language.Unknown);
        }

        [TestCase("月刊シリーズタイトル 2026年11月号 [雑誌] [CBZ]")]
        [TestCase("週刊シリーズタイトル 2026年47号（2026年10月21日発売号） [雑誌] [CBZ]")]
        [TestCase("シリーズタイトル 34巻【完】")]
        [TestCase("(一般コミック) [川村秋人] シリーズタイトル 第01-12巻 全")]
        public void should_parse_japanese_from_kana_in_title_when_tokens_are_kanji_only(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle).Languages.Should().Equal(Language.Japanese);
        }

        [TestCase("【漫貓&愛戀字幕組】[系列标题/系列标题/シリーズタイトル][Series Title][01_03][BIG5][Scan.HD]")]
        [TestCase("シリーズタイトル 第10巻 [简体]")]
        public void should_keep_explicit_chinese_marker_when_title_has_kana(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle).Languages.Should().Contain(Language.Chinese);
        }

        [TestCase("Series Title v01 [ENG vol 01]")]
        [TestCase("Series Title v01-03 [English vol 01-03]")]
        [TestCase("Series Title 第100-101巻 [ENG vol 100-101]")]
        [TestCase("Series Title 第100巻 [English vol 100]")]
        public void should_keep_language_in_bracket_after_latin_volume(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle).Languages.Should().Equal(Language.English);
        }

        [TestCase("Japanese Tales V01C05 ENG")]
        public void should_not_parse_language_from_series_title(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().BeEquivalentTo(new[] { Language.English });
        }

        [TestCase("The.Series.Title.and.The.Other.Series.T05.2025.FRENCH.HYBRiD.COMiC.CBZ.eBook-TONER")]
        [TestCase("Comics.FR.-.AP.Series.Title.(Garden.Comics).-.07 (FoX-momorfle)[1600px] (cbz)")]
        [TestCase("[ScanTeam] Series Title Vol.105 Ch.1060 (French) (Digital)")]
        [TestCase("Series.Title.Tome.72.French.Retail.Comic.eBook-ScanGroup")]
        [TestCase("[Spring] Series Title T21 (2024) (French) (Retail)")]
        [TestCase("Series.Title.T21.2024.VF.Retail.Comic.eBook-ScanGroup")]
        [TestCase("[TeamFR] The Series Title T39 Ch.410 (VF) [Retail]")]
        [TestCase("Series.x.Title.T13.2024.TRUEFRENCH.Retail.Comic.eBook-GroupFR")]
        [TestCase("Series.Title.T27.2025.VFF.Retail.Comic.eBook-TONER")]
        [TestCase("Series.Title.T108.2025.VFQ.Scan.Comic.eBook-ScanTeam")]
        [TestCase("[Lace] Series Title T17 (French) (2025) (Digital)")]
        [TestCase("Series Title v01c05 FRENCH v2 (Digital)")]
        [TestCase("Series Title T21 [Manga Français]")]
        [TestCase("Series Title T21 [Manga Francais]")]
        public void should_parse_language_french(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.French);
        }

        [TestCase("[GroupName] Series Title Vol.05 (2024) (French) (English) (Retail)")]
        [TestCase("Series.Title.Vol.05.2024.Eng.Fra.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.08.2024.FR.ENG.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_french_english(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);

            result.Should().Contain(Language.French);
            result.Should().Contain(Language.English);
        }

        [TestCase("[ScanGroup] Series Title Vol.105 Ch.1060 (Spanish) (Digital)")]
        [TestCase("Series.Title.Tomo.72.Spanish.Retail.Comic.eBook-ScanGroup")]
        [TestCase("[Sleighflag] Series Title Vol.21 (2024) (Castellano) (Retail)")]
        [TestCase("The.Series.Title.Vol.39.2024.Castellano.Retail.Comic.eBook-GrupoScan")]
        [TestCase("Series x Title Vol.13 (2024) (Español) (Digital) (GrupoScan)")]
        public void should_parse_language_spanish(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Spanish);
        }

        [TestCase("bb series title band 9 im garten zeichne ich neue karten")]
        [TestCase("[ScanGroup] Series Title Band.105 Kap.1060 (German) (Digital)")]
        [TestCase("Series.Title.Band.72.German.Retail.Comic.eBook-ScanGroup")]
        [TestCase("[Juggler] Series Title Bd.21 (2024) (German) (Retail)")]
        [TestCase("The.Series.Title.Bd.39.2024.Ger.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series x Title Band 13 (2024) (German) (Digital) (ScanTeam)")]
        [TestCase("Series.Title.Bd.17.2025.German.DL.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Bd.27.2025.Ger.Dub.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.14.2025.German.Retail.Comic.eBook-BitBook")]
        [TestCase("[ScanDE] Series Title Band 34 Kap.139 (Ger) [Retail]")]
        [TestCase("Series.Title.Band.108.2025.SwissGerman.Scan.Comic.eBook-ScanTeam")]
        public void should_parse_language_german(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.German);
        }

        [TestCase("[ScanGroup] Series Title Vol.105 Cap.1060 (Italian) (Digital)")]
        [TestCase("Series.Title.Vol.72.Italian.Retail.Comic.eBook-ScanGroup")]
        [TestCase("[Writercomics] Series Title Vol.21 (2024) (ITA) (Retail)")]
        [TestCase("The.Series.Title.Vol.39.2024.Ita.Retail.Comic.eBook-ScanGroup")]
        [TestCase("[ScanITA] Series x Title Vol.13 Cap.090 (ITA) [Retail]")]
        public void should_parse_language_italian(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Italian);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 (Danish) (Retail)")]
        [TestCase("Series.Title.Vol.05.2024.Danish.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_danish(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Danish);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 (Dutch) (Retail)")]
        [TestCase("Series.Title.Vol.05.2024.Dutch.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_dutch(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Dutch);
        }

        [TestCase("Series Title - Chapter Title | Alternate Title (2023-2024) (Japanese) (Digital) (1r0n)")]
        [TestCase("Series Title | Alternate Title v01-06 (2024-2026) (Japanese) (Omnibus Edition) (Digital) (1r0n)")]
        [TestCase("Series Title v01-28 (2015-2025) (Japanese) (2-in-1 Edition) (Digital) (XRA9, danke-Empire, Rillant)")]
        [TestCase("[Unpaid Ferryman] Series Title: Alternate Title v01-31 (2022-2025) (JPN) (Digital) (danke-Empire, Kaos, Rillant)")]
        [TestCase("[sandoe41] Series Title Vol. 01-20 (Japanese) (Digital) (DigitalSeriesFan + danke-Empire)")]
        [TestCase("Series, Title 133 (2024) (JPN) (Digital) (danke-Empire)")]
        [TestCase("Series Title's 30s 001-069 as v01-16 + 70 (Japanese) (Digital) (danke-Empire + Aquila) [Oak]")]
        [TestCase("(画集・設定資料集) [Leaf-Star] Series Title material XIII")]
        [TestCase("[Erai-raws] シリーズタイトル / Series Title - Ch.271 (JA) [Retail]")]
        [TestCase("[ScanGroup] シリーズタイトル / Series Title Vol.108 Ch.1120 (Japanese) [Retail]")]
        [TestCase("[ScanGroup] シリーズタイトル / Series Title Vol.34 Ch.139 (Japanese) [Digital]")]
        [TestCase("[SubsPlease] シリーズタイトル Ch.430 (JPN) [Retail]")]
        [TestCase("[GroupJP] シリーズタイトル / Series Title Vol.17 Ch.178 (JA) [Digital]")]
        [TestCase("[翻訳組] シリーズタイトル / Series Title Vol.21 (Japanese) (2024) (Retail)")]
        [TestCase("One.Willow.Ebooks-Series.Title.Vol.07.Volume.Title.2023.JPN.Hybrid.Comic.eBook-BitBook")]
        [TestCase("[Sloth] シリーズタイトル (Alternate Title) Vol.01-34 (Japanese) (Retail) (Digital)")]
        [TestCase("[Condor] シリーズタイトル (SERIESTITLE) Vol.72 (JPN) [Retail]")]
        [TestCase("シリーズタイトル.Vol.29.2025.JPN.Retail.Comic.eBook-ScanGroup")]
        [TestCase("[星光社] シリーズタイトル Vol.01 (Japanese) (Retail)")]
        [TestCase("Series Title v04 (JPN)")]
        [TestCase("Series Title: Alternate Title Vol. 21 (Nihongo)")]
        [TestCase("Series Title: Alternate Title (Light Novel) Vol. 19 (JPN)")]
        [TestCase("Series Title: Alternate Title Volume 1 (Nippon)")]
        [TestCase("[ScanJP] シリーズタイトル / Alternate Title Vol.23 Ch.205 (JA) [Retail] [Digital]")]
        [TestCase("[漫画RAW] SERIES×TITLE Vol.13 (JPN) [Retail]")]
        [TestCase("Series Title: Complete (JPN)")]
        [TestCase("シリーズタイトル 1巻")]
        [TestCase("シリーズタイトル 34巻")]
        [TestCase("シリーズタイトル 第271話")]
        [TestCase("シリーズタイトル 第700話")]
        [TestCase("[RAW] シリーズタイトル 23巻")]
        [TestCase("シリーズタイトル 17巻 (2024)")]
        public void should_parse_language_japanese(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Japanese);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 (Icelandic) (Retail)")]
        [TestCase("Series.Title.Vol.05.2024.Icelandic.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_icelandic(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Icelandic);
        }

        [TestCase("[ScanGroup] 系列标题 / Series Title Vol.29 (Chinese) (Digital)")]
        [TestCase("[扫图组] 系列标题 / Series Title Vol.108 Ch.1120 (CHS) [Digital]")]
        [TestCase("[翻译组] 系列标题 Vol.29 Ch.271 (CHT) [Retail]")]
        [TestCase("[abc] 系列标题 Vol.39 Ch.430 [BIG5]")]
        [TestCase("[abc] 系列标题 Vol.34 Ch.139 [GB]")]
        [TestCase("[abc] 系列标题 Vol.21 [繁中]")]
        [TestCase("[abc] 系列标题 Vol.23 [繁体]")]
        [TestCase("[abc] 系列标题 Vol.13 [简繁外挂]")]
        [TestCase("[abc] 系列标题 Vol.17 [简繁内封字幕]")]
        [TestCase("[ABC字幕组] 系列标题 Vol.105 [Retail]")]
        [TestCase("[喵萌奶茶屋&LoliHouse] 系列标题 / Alternate Title - 17 [中日双语字幕]")]
        [TestCase("[ScanCN] 系列标题 / Alternate Title Vol.31 (Cantonese) (Digital)")]
        [TestCase("[翻译组] 系列标题 / Series Title Vol.72 Ch.700 (Mandarin) (Retail)")]
        [TestCase("Series.Title.Vol.14.2025.Chinese.Retail.Comic.eBook-ScanGroup")]
        [TestCase("[漫画组] 系列标题 / Alternate Title Vol.37 (CHS) [Digital]")]
        [TestCase("[扫漫组] 系列标题 / Series Title Vol.74 Ch.686 (Chinese) [Retail]")]
        [TestCase("[中文组] 系列标题 / Alternate Title Vol.35 (CHT) [Digital]")]
        [TestCase("国语音轨.Series.Title.Vol.108.2024.Retail.Comic.eBook-ScanGroup")]
        [TestCase("系列标题 第1120卷")]
        [TestCase("系列标题 第72册")]
        [TestCase("系列标题 第271话")]
        [TestCase("卷108 系列标题")]
        [TestCase("册35 系列标题")]
        [TestCase("[汉化组] 系列标题 第34卷")]
        public void should_parse_language_chinese(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Chinese);
        }

        [TestCase("[ScanGroup] 시리즈 제목 / Series Title Vol.14 (Korean) (Digital)")]
        [TestCase("[스캔팀] 시리즈 제목 / Series Title Vol.108 Ch.1120 (Korean) [Retail]")]
        [TestCase("[KR-Scans] 시리즈 제목 / Series Title Vol.03 Ch.600 (Korean) [Digital]")]
        [TestCase("Series.Title.Vol.14.2025.Korean.Retail.Comic.eBook-ScanGroup")]
        [TestCase("[한국어] 시리즈 제목 / Alternate Title Vol.10 (KOR) [Digital]")]
        [TestCase("[스캔그룹] 시리즈 제목 / Series Title Vol.09 Ch.544 (Korean) [Retail]")]
        [TestCase("[KoreanScans] 시리즈 제목 / Series Title Vol.72 (Korean) (Retail)")]
        [TestCase("[한국팀] 시리즈 제목 / Series Title Vol.74 (Korean) (Digital)")]
        [TestCase("[KR스캔] 시리즈 제목 / Series Title Vol.21 (KOR) [Retail]")]
        [TestCase("Series.Title.Vol.03.2024.Korean.Retail.Comic.eBook-ScanGroup")]
        [TestCase("[스캔조] 시리즈 제목 / Series Title Vol.29 (Korean) [Digital]")]
        [TestCase("시리즈 제목 14권")]
        [TestCase("시리즈 제목 29회")]
        [TestCase("시리즈 제목 1120화")]
        [TestCase("시리즈 제목 10장")]
        [TestCase("제14권 시리즈 제목")]
        [TestCase("시리즈 제목 시즌1")]
        [TestCase("시리즈 제목 72권#200.zip")]
        [TestCase("시즌2 시리즈 제목")]
        public void should_parse_language_korean(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Korean);
        }

        [TestCase("Series.Title.Vol.05.2024.LAV.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.08.2024.LV.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.12.2024.LATViAN.Retail.Comic.eBook-ScanGroup")]
        [TestCase("[ScanGroup] Series Title Vol.05 (LAV) (Retail) (ENG) (LV)")]
        public void should_parse_language_latvian(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Latvian);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 (Russian) (Digital)")]
        [TestCase("Series.Title.Vol.05.2024.Russian.Retail.Comic.eBook-ScanGroup")]
        [TestCase("[RUS-Scans] Series Title Vol.108 Ch.1120 (Rus) [Digital]")]
        [TestCase("Series.Title.Vol.72.2024.RU.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Название серии Том 108")]
        [TestCase("Название серии Том.72")]
        [TestCase("Название серии Тома 34")]
        [TestCase("Глава 271 Название серии")]
        [TestCase("Название серии Глава.205")]
        [TestCase("Название серии Главы 178")]
        public void should_parse_language_russian(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Russian);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 (Polish) (Retail)")]
        [TestCase("Series.Title.Vol.05.2024.PL.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.05.2024.PLLEK.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.05.2024.PL-LEK.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.05.2024.LEKPL.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.05.2024.LEK-PL.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.05.2024.PLDUB.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.05.2024.PL-DUB.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.05.2024.DUBPL.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.05.2024.DUB-PL.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_polish(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Polish);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 (Vietnamese) (Digital)")]
        [TestCase("Series.Title.Vol.05.2024.Vietnamese.Retail.Comic.eBook-ScanGroup")]
        [TestCase("[VietScans] Series Title Vol.108 Ch.1120 (Vietnamese) [Digital]")]
        public void should_parse_language_vietnamese(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Vietnamese);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 (Swedish) (Retail)")]
        [TestCase("Series.Title.Vol.05.2024.Swedish.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_swedish(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Swedish);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 (Norwegian) (Retail)")]
        [TestCase("Series.Title.Vol.05.2024.Norwegian.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_norwegian(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Norwegian);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 (Finnish) (Retail)")]
        [TestCase("Series.Title.Vol.05.2024.Finnish.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_finnish(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Finnish);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 (Turkish) (Retail)")]
        [TestCase("Series.Title.Vol.05.2024.Turkish.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_turkish(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Turkish);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 (Portuguese) (Retail)")]
        [TestCase("Series.Title.Vol.05.2024.Portuguese.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_portuguese(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Portuguese);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 (FLEMISH) (Retail)")]
        [TestCase("Series.Title.Vol.05.2024.FLEMISH.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_flemish(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Flemish);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 (Greek) (Retail)")]
        [TestCase("Series.Title.Vol.05.2024.Greek.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_greek(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Greek);
        }

        [TestCase("Series.Title.Vol.05.2024.Retail.Comic.HUNDUB.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.05.2024.ENG.HUN.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.05.2024.HUN.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_hungarian(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Hungarian);
        }

        [TestCase("[ScanGroup] Series Title Vol.01-03 (HebDub) (Retail)")]
        public void should_parse_language_hebrew(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Hebrew);
        }

        [TestCase("Series.Title.Vol.05.2024.LT.EN.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_lithuanian(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Lithuanian);
        }

        [TestCase("Series.Title.Vol.05.2024.CZ.EN.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_czech(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Czech);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 (ARABIC) (Digital)")]
        [TestCase("Series.Title.Vol.05.2024.ARABIC.Retail.Comic.eBook-ScanGroup")]
        [TestCase("[عربي] عنوان السلسلة / Series Title Vol.108 (Arabic) [Digital]")]
        public void should_parse_language_arabic(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Arabic);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 [Hindi] [Digital]")]
        [TestCase("Series Title Vol.05 (2024) (Hindi) (Digital) (ScanGroup)")]
        public void should_parse_language_hindi(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Hindi);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 (Bulgarian) (Retail)")]
        [TestCase("Series.Title.Vol.05.2024.BGAUDIO.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.05.2024.BG.AUDIO.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_bulgarian(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Bulgarian);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Malayalam (Digital)")]
        [TestCase("Series.Title.Vol.05.Malayalam.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_malayalam(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Malayalam);
        }

        [TestCase("Название серии (Том 1, розділи 1-5) / Alternate Title (Volume 1, chapters 1-5) (2022) Retail Ukr/Eng")]
        [TestCase("Название серии 81 (Том 1) / Alternate Title 81 (Volume 1) (2022) Retail Ukr/Eng")]
        [TestCase("Название серии (Том 1) / Alternate Title (Volume 1) (2021) Digital Ukr/Eng")]
        public void should_parse_language_ukrainian(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Ukrainian);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 (Slovak) (Retail)")]
        [TestCase("Series.Title.Vol.05.2024.ENG.SK.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_slovak(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Slovak);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 (THAI) (Digital)")]
        [TestCase("Series.Title.Vol.05.2024.THAI.Retail.Comic.eBook-ScanGroup")]
        [TestCase("[ThaiScans] ชื่อซีรีส์ / Series Title Vol.108 (Thai) [Digital]")]
        [TestCase("[ทีมแปล] ชื่อซีรีส์ / Series Title Vol.72 (Thai) [Retail]")]
        [TestCase("Series.Title.Vol.14.2025.THAI.Retail.Comic.eBook-ScanGroup")]
        [TestCase("[TH-Scans] ชื่อซีรีส์ / Series Title Vol.23 (Thai) [Digital]")]
        [TestCase("[สแกนไทย] ชื่อซีรีส์ / Series Title Vol.29 (THAI) [Retail]")]
        [TestCase("ชื่อซีรีส์ เล่ม 108")]
        [TestCase("ชื่อซีรีส์ เล่มที่ 72")]
        [TestCase("ชื่อซีรีส์ บทที่ 205")]
        [TestCase("ชื่อซีรีส์ ตอนที่ 271")]
        public void should_parse_language_thai(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Thai);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 (Brazilian) (Digital)")]
        [TestCase("Series.Title.Vol.05.2024.Dublado.Retail.Comic.eBook-ScanGroup")]
        [TestCase("[BR-Scans] Series Title Vol.108 (Brazilian) [Digital]")]
        public void should_parse_language_portuguese_brazil(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.PortugueseBrazil);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 (Latino) (Digital)")]
        [TestCase("Series.Title.Vol.05.2024.Latino.Retail.Comic.eBook-ScanGroup")]
        [TestCase("[LatinScans] Series Title Vol.108 (Latino) [Digital]")]
        [TestCase("Series.Title.Vol.72.2024.Retail.Comic.eBook.Latino.ScanGroup")]
        public void should_parse_language_spanish_latino(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.SpanishLatino);
        }

        [TestCase("Series Title c1100 [PT-BR] (ScanGroup)", "Portuguese (Brazil)")]
        [TestCase("Series Title c1100 [ES-LA] (ScanGroup)", "Spanish (Latino)")]
        [TestCase("Series Title c1100 (es-419) [ScanGroup]", "Spanish (Latino)")]
        [TestCase("Series No. 3 c120 [EN] [ScanGroup]", "English")]
        [TestCase("Series No. 3 c120 [ID] [ScanGroup]", "Indonesian")]
        [TestCase("Series No. 3 c120 (FR) [ScanGroup]", "French")]
        [TestCase("Series No. 3 c120 [es] [ScanGroup]", "Spanish")]
        public void should_parse_bracketed_language_code(string postTitle, string language)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Select(l => l.Name).Should().Contain(language);
        }

        [Test]
        public void should_not_add_bracketed_language_twice()
        {
            LanguageParser.ParseLanguages("Series Title c1100 [DE] [ScanGroup]").Should().BeEquivalentTo(new[] { Language.German });
        }

        [TestCase("Series No. 3 c120 [EN-SUB] [ScanGroup]")]
        [TestCase("Series No. 3 c120 [TL] [ScanGroup]")]
        [TestCase("Series No. 3 c120 [Dendo] [ScanGroup]")]
        [TestCase("Series No. 3 c120 (2020) [ScanGroup]")]
        public void should_not_parse_bracketed_language_code(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().BeEquivalentTo(new[] { Language.Unknown });
        }

        [TestCase("Series.Title.Vol.05.2024.RoDubbed.Retail.Comic.eBook-ScanGroup")]
        [TestCase("[ScanGroup] Series Title Vol.05 (ROMANIAN) (2024) (Retail)")]
        public void should_parse_language_romanian(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Romanian);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 (2024) (Esp) (Cat) (Retail)")]
        [TestCase("[ScanGroup] Series Title Vol.05 (2024) (SPA-CAT) (Retail)")]
        [TestCase("[ScanGroup] Series Title Vol.05 (2024) (Castellano) (Catalán) (Retail)")]
        public void should_parse_language_catalan(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Catalan);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 (2024) (Azerbaijan.Dubbed) (Retail)")]
        [TestCase("[ScanGroup] Series Title Vol.05 (2024) (Azerbaijani Dubbed) (Retail)")]
        public void should_parse_azerbaijani(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Languages.Count.Should().Be(1);
            result.Languages.Should().Contain(Language.Azerbaijani);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 (2024) (Uzbekistan.Dubbed) (Retail)")]
        [TestCase("[ScanGroup] Series Title Vol.05 (2024) (Uzbek.Dubbed) (Retail)")]
        public void should_parse_uzbek(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Languages.Count.Should().Be(1);
            result.Languages.Should().Contain(Language.Uzbek);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 Ch.040 (Urdu) (Digital)")]
        [TestCase("Series.Title.Vol.05.2024.Urdu.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_urdu(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Urdu);
        }

        [TestCase("Series.Title.Vol.05.2025.Romansh.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Comic.Title.Vol.05.2025.Rumantsch.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series Title Vol.05 (2025) (Romansch) (Retail)")]
        public void should_parse_language_romansh(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Romansh);
        }

        [TestCase("Series.Title.Vol.05.2025.Georgian.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.05.2025.Geo.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.05.2025.KA.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_georgian(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Georgian);
        }

        [TestCase("[ScanGroup] Manga Title Vol.05 (2024) (Hindi) (English) (Retail)")]
        [TestCase("Series Title Vol.05 (2024) [Hindi+English] (Digital) (ScanGroup)")]
        public void should_parse_hindi_and_english(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().BeEquivalentTo(new[] { Language.Hindi, Language.English });
        }

        [TestCase("[ScanGroup] Series Title Vol.05 (2024) (Esp) (Cat) (Retail)")]
        [TestCase("[ScanGroup] Comic Title Vol.05 (2024) (SPA-CAT) (Retail)")]
        public void should_parse_spanish_and_catalan(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().BeEquivalentTo(new[] { Language.Spanish, Language.Catalan });
        }

        [TestCase("[ScanGroup] Series Title Vol.05 (2024) (Esp) (Ing) (Cat) (Retail)")]
        public void should_parse_english_spanish_and_catalan(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().BeEquivalentTo(new[] { Language.English, Language.Spanish, Language.Catalan });
        }

        [TestCase("Series.Title.Vol.05.2025.RU-KA.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_russian_and_georgian(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().BeEquivalentTo(new[] { Language.Russian, Language.Georgian });
        }

        [TestCase("Series.Title.Vol.05.2024.Irish.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.05.2024.Gaeilge.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series Title Vol 05 2024 Irish Retail Comic eBook-ScanGroup")]
        public void should_parse_language_irish(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Irish);
        }

        [TestCase("Series.Title.Vol.05.2024.Eng.Fra.Ger.Ita.Por.Spa.Retail.Comic.eBook-ScanGroup")]
        public void should_parse_language_english_french_german_italian_portuguese_spanish(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().BeEquivalentTo(new[]
            {
                Language.English,
                Language.French,
                Language.German,
                Language.Italian,
                Language.Portuguese,
                Language.Spanish
            });
        }

        [TestCase("[喵萌奶茶屋&LoliHouse] 系列标题 / Alternate Title Vol.29 [中日双语字幕]")]
        public void should_parse_chinese_and_japanese(string postTitle)
        {
            var result = LanguageParser.ParseLanguages(postTitle);
            result.Should().Contain(Language.Chinese);
            result.Should().Contain(Language.Japanese);
        }

        [TestCase("Series.Title.Vol.05.German.DL.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.05.GERMAN.DL.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series.Title.Vol.05.2024.German.DL.Retail.Comic.eBook-ScanGroup")]
        public void should_add_original_language_to_german_release_with_dl_tag(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Languages.Count.Should().Be(2);
            result.Languages.Should().Contain(Language.German);
            result.Languages.Should().Contain(Language.Original);
        }

        [TestCase("Series.Title.Vol.05.2024.German.ML.Retail.Comic.eBook-ScanGroup")]
        public void should_add_original_language_and_english_to_german_release_with_ml_tag(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Languages.Count.Should().Be(3);
            result.Languages.Should().Contain(Language.German);
            result.Languages.Should().Contain(Language.Original);
            result.Languages.Should().Contain(Language.English);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 (Original) (Retail)")]
        [TestCase("[ScanGroup] Series Title Vol.05 (Orig) (Retail)")]
        [TestCase("Series Title Vol.05 (2024) [Hybrid] (3 Languages + Original)")]
        public void should_parse_original_title_from_release_name(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Languages.Count.Should().Be(1);
            result.Languages.Should().Contain(Language.Original);
        }

        [TestCase("Останній том (Том 1) / The Last Volume (Volume 1) (2024) Retail Ukr/Eng")]
        [TestCase("Справжня серія (Том 1-3) / True Series (Volume 1-3) (2014-2019) Retail Ukr/Eng")]
        [TestCase("Серія (Том 1-3) / The Series (Volumes 1-3) (2019-2022) Digital Ukr/Eng")]
        public void should_parse_english_and_ukranian(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Languages.Count.Should().Be(2);
            result.Languages.Should().Contain(Language.Ukrainian);
            result.Languages.Should().Contain(Language.English);
        }

        [TestCase("Серія (Том 1, розділи 01-26) / Series (Volume 1, chapters 01-26) (2018) Retail Ukr/Tur")]
        public void should_parse_turkish_and_ukranian(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Languages.Count.Should().Be(2);
            result.Languages.Should().Contain(Language.Ukrainian);
            result.Languages.Should().Contain(Language.Turkish);
        }

        [TestCase("Series.Title.Vol.05.2024.GERMAN.Retail.Comic.eBook-ScanGroup")]
        [TestCase("Series Title Vol.05 (2024) (GERMAN) (Retail) (ScanGroup)")]
        public void should_not_add_original_language_to_german_release_without_dl_tag(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Languages.Count.Should().Be(1);
            result.Languages.Should().Contain(Language.German);
        }

        [TestCase("Title.the.Series.2009.S01E14.ICELANDIC.HDTV.XviD-LOL", "Icelandic")]
        [TestCase("Title.the.Series.2009.S01E14.FINNISH.HDTV.XviD-LOL", "Finnish")]
        [TestCase("Title.the.Series.2009.S01E14.VIETNAMESE.HDTV.XviD-LOL", "Vietnamese")]
        [TestCase("Title.the.Series.2009.S01E14.Italian.HDTV.XviD-LOL", "Italian")]
        [TestCase("Title.the.Series.S01.Irish.1080p.WEB-DL.h264-RlsGrp", "Irish")]
        [TestCase("Title.the.Series.S01E01.FLEMISH.HDTV.x264-BRiGAND", "Flemish")]
        public void should_parse_language_regardless_of_culture(string postTitle, string languageName)
        {
            var current = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");

            try
            {
                var result = LanguageParser.ParseLanguages(postTitle);
                result.Should().Contain(Language.All.Single(l => l.Name == languageName));
            }
            finally
            {
                CultureInfo.CurrentCulture = current;
            }
        }
    }
}
