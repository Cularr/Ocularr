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
        [TestCase("[hchcsen] Mobile Series 00 V01 [Retail ScanFHD] (Kidou Senshi Gundam 00 Volume 1)", "Mobile Series 00", 1)]
        [TestCase("[HorribleRips] Mobile Series 00 Volume 1 [ScanFHD]", "Mobile Series 00", 1)]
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
        [TestCase("ワンピース 第108巻", "ワンピース", 108)]
        [TestCase("進撃の巨人 34巻", "進撃の巨人", 34)]
        [TestCase("[RAW] 呪術廻戦 第29巻", "呪術廻戦", 29)]

        // Korean native volume markers (권 = volume)
        [TestCase("원피스 108권", "원피스", 108)]
        [TestCase("나 혼자만 레벨업 14권", "나 혼자만 레벨업", 14)]
        [TestCase("신의 탑 3권", "신의 탑", 3)]

        // Chinese native volume markers (卷 = volume, 册 = volume)
        [TestCase("海贼王 第108卷", "海贼王", 108)]
        [TestCase("进击的巨人 卷34", "进击的巨人", 34)]
        [TestCase("火影忍者 第72册", "火影忍者", 72)]
        [TestCase("系列 第3集 (Digital)", "系列", 3)]
        [TestCase("作品 第2回戦 第3巻", "作品 第2回戦", 3)]

        // Thai native volume markers (เล่ม = volume)
        [TestCase("วันพีซ เล่ม 108", "วันพีซ", 108)]
        [TestCase("นารูโตะ เล่มที่ 72", "นารูโตะ", 72)]

        // Russian native volume markers (Том = volume)
        [TestCase("Ван Пис Том 108", "Ван Пис", 108)]
        [TestCase("Наруто Тома 72", "Наруто", 72)]
        [TestCase("Yen.Press.-.Solo.Leveling.Vol.13.Comic.2025.Retail.Comic.eBook-BitBook", "Solo Leveling", 13)]
        [TestCase("Dark.Horse-Berserk.Vol.39.2018.Hybrid.Comic.eBook-BitBook", "Berserk", 39)]
        [TestCase("Digital.Manga.Inc.-.Aria.The.Scarlet.Ammo.Vol.01.2014.Retail.Comic.EPUB.eBook-BitBook", "Aria The Scarlet Ammo", 1)]
        [TestCase("X-Men.Vol.01.2020.Retail.Comic.eBook-BitBook", "X-Men", 1)]
        [TestCase("VIZ.Media.Chainsaw.Man.Vol.05.2021.HYBRiD.MANGA.eBook-PNLS", "Chainsaw Man", 5)]
        [TestCase("VIZ.Media.-.Chainsaw.Man.Vol.21.2026.HYBRID.MANGA.eBook-21A1", "Chainsaw Man", 21)]
        [TestCase("Kodansha.USA.Attack.on.Titan.Vol.01.2012.Retail.MANGA.eBook-XYZ", "Attack on Titan", 1)]
        [TestCase("Marvel.Zombies.Vol.01.2006.Retail.Comic.eBook-BitBook", "Marvel Zombies", 1)]
        [TestCase("DC.Comics.Bombshells.Vol.01.2016.Retail.Comic.eBook-BitBook", "DC Comics Bombshells", 1)]
        [TestCase("Marvel.Comics.Presents.Vol.01.2019.Retail.Comic.eBook-BitBook", "Marvel Comics Presents", 1)]
        [TestCase("Dark.Horse.Presents.Vol.01.2012.Retail.Comic.eBook-BitBook", "Dark Horse Presents", 1)]
        [TestCase("The.Amazing.Spider-Man.Vol.01.2020.Retail.Comic.eBook-BitBook", "The Amazing Spider-Man", 1)]
        [TestCase("Spider.Man-Deadpool.Vol.01.2020.Retail.Comic.eBook-BitBook", "Spider Man-Deadpool", 1)]
        [TestCase("Berserk_v41__2022___Digital___XRA-Empire_", "Berserk", 41)]
        [TestCase("Solo Leveling v12 (2025) (Digital) (LuCaZ) (cbz)", "Solo Leveling", 12)]
        [TestCase("13DL.APP-Tensei Ecchi Mao v01.rar", "Tensei Ecchi Mao", 1)]
        [TestCase("DLRAW.APP_Itsuka Otogibanashi ni Naru Made v01.rar", "Itsuka Otogibanashi ni Naru Made", 1)]
        [TestCase("[Group] Kagurabachi Vol. 01 (Digital)", "Kagurabachi", 1)]
        [TestCase("Spy x Family Band 13 (2024) (German) (Digital)", "Spy x Family", 13)]
        [TestCase("Spy x Family Bd. 13 (Digital)", "Spy x Family", 13)]
        [TestCase("Naruto Tomo 72 (Digital)", "Naruto", 72)]
        [TestCase("Chainsaw.Man.Bd.17.2025.German.DL.Retail.Comic.eBook-ScanGroup", "Chainsaw Man", 17)]
        [TestCase("VIZ.Media.Jujutsu.Kaisen.Vol.30.2025.Retail.eBook", "Jujutsu Kaisen", 30)]
        [TestCase("[Oshi No Ko] v13", "Oshi No Ko", 13)]
        [TestCase("[xPearse] Kyochuu Rettou Volume 1 [English] [Manga] [Volume Scans]", "Kyochuu Rettou", 1)]
        [TestCase("Mob Psycho 100 v02 (2019) (Digital) (Shizu).cbz", "Mob Psycho 100", 2)]
        [TestCase("NEEDLESS_Vol.4_-_Simeon_6_v2_[SugoiSugoi].rar", "NEEDLESS", 4)]
        [TestCase("スライム倒して300年、知らないうちにレベルMAXになってました 1巻", "スライム倒して300年、知らないうちにレベルMAXになってました", 1)]
        [TestCase("Conquistador_Tome_2", "Conquistador", 2)]
        [TestCase("Chevaliers d'Héliopolis T3 - Rubedo, l'oeuvre au rouge (Jodorowsky & Jérémy)", "Chevaliers d'Héliopolis", 3)]
        [TestCase("The Space Pirate COBRA v11 - Magic Doll Vol.1 [MDKM] (Creek & River)", "The Space Pirate COBRA", 11)]
        [TestCase("Blade Runner 2019 - Volume 1.pdf", "Blade Runner 2019", 1)]
        [TestCase("Blade Runner 2019 - Tome 1.cbz", "Blade Runner 2019", 1)]
        [TestCase("ACCA - 13-Territory Inspection Department v01 (2017) (Digital) (Uasaha).cbz", "ACCA - 13-Territory Inspection Department", 1)]
        [TestCase("My Unique Skill Makes Me OP Even at Level 1 v01 (2021) (Digital) (danke-Empire) (F).cbz", "My Unique Skill Makes Me OP Even at Level 1", 1)]
        [TestCase("Otherworldly Munchkin - Let's Speedrun the Dungeon with Only 1 HP! v01 (2020) (Digital) (danke-Empire) (F).cbz", "Otherworldly Munchkin - Let's Speedrun the Dungeon with Only 1 HP!", 1)]
        [TestCase("Saving 80,000 Gold in Another World for my Retirement v01 (2019) (Digital) (danke-Empire).cbz", "Saving 80,000 Gold in Another World for my Retirement", 1)]
        [TestCase("Umineko When They Cry - Episode 1 - Legend of the Golden Witch v01 (2-in-1 Edition) (2012) (Digital SD) (Ushi) (Spreads Joined).cbz", "Umineko When They Cry - Episode 1 - Legend of the Golden Witch", 1)]
        [TestCase("JoJo's Bizarre Adventure - Part 1 - Phantom Blood v01 (2014) (Digital) (BlackManta-Empire).cbz", "JoJo's Bizarre Adventure - Part 1 - Phantom Blood", 1)]
        [TestCase("Ascendance of a Bookworm - Part 01 v01 (2021) (Digital) (Ushi).cbz", "Ascendance of a Bookworm - Part 01", 1)]
        [TestCase("Path of the Assassin v09 - Battle for Power Part 1 (2008) (Digital) (Lovag-Empire).cbz", "Path of the Assassin", 9)]
        [TestCase("Kaiju No. 8 v01 (2021) (Digital) (1r0n) (f).cbz", "Kaiju No  8", 1)]
        [TestCase("No. 5 v01 (2021) (Digital) (1r0n) (f2).cbz", "No  5", 1)]
        [TestCase("Some Manga v01 (2015) (Digital) (Mr. Kimiko-c1fi7).cbz", "Some Manga", 1)]
        [TestCase("Series - Vol 1 - Not Vol but Voldemort", "Series", 1)]
        [TestCase("Tonikaku Kawaii Vol-1 (Ch 01-08)", "Tonikaku Kawaii", 1)]
        [TestCase("[SugoiSugoi]_NEEDLESS_Vol.2_-_Disk_The_Informant_5_[ENG].rar", "NEEDLESS", 2)]
        [TestCase("Battle Royale, v01 (2000) [TokyoPop] [Manga-Sketchbook]", "Battle Royale,", 1)]
        [TestCase("Highschool of the Dead - Full Color Edition v02 [Uasaha] (Yen Press)", "Highschool of the Dead", 2)]
        [TestCase("Esquire 6권 2021년 10월호", "Esquire", 6)]
        [TestCase("죠시라쿠! 2년 후 1권", "죠시라쿠! 2년 후", 1)]
        [TestCase("Rent-a-(Really Shy)-Girlfriend Vol 01", "Rent-a-(Really Shy)-Girlfriend", 1)]
        [TestCase("Rent-a-(Really Shy)-Girlfriend (Digital) Vol 01", "Rent-a-(Really Shy)-Girlfriend", 1)]
        [TestCase("The Long Summer of August 31 Vol. 1.cbz", "The Long Summer of August 31", 1)]
        [TestCase("Invincible Vol 01 Family matters (2005) (Digital).cbr", "Invincible", 1)]
        [TestCase("Chew v1 - Taster´s Choise (2012) (Digital) (1920) (Kingpin-Empire)", "Chew", 1)]
        [TestCase("Fables 2010 Vol. 1 Legends in Exile", "Fables 2010", 1)]
        [TestCase("ワンピース 12巻(完)", "ワンピース", 12)]
        [TestCase("데스노트 12권(완)", "데스노트", 12)]
        [TestCase("進撃の巨人 34巻【完】", "進撃の巨人", 34)]
        [TestCase("러브크래프트 전집 4권(完)", "러브크래프트 전집", 4)]
        [TestCase("Annual Stories v01", "Annual Stories", 1)]
        [TestCase("Series Volume Stories v12", "Series Volume Stories", 12)]
        [TestCase("Master Keaton v01 (2014) (Digital) (Group)", "Master Keaton", 1)]
        [TestCase("Hybrid Child v01", "Hybrid Child", 1)]
        [TestCase("Scan2Go v01", "Scan2Go", 1)]
        [TestCase("Retail Therapy v03 (Digital)", "Retail Therapy", 3)]
        [TestCase("Sekirei v19 - 365 Days Without Her (2018) (Digital) (RedRain).cbz", "Sekirei", 19)]
        [TestCase("Showa - A History of Japan v01 - 1926-1939 (2013) (Digital) (XRA-Empire).cbz", "Showa - A History of Japan", 1)]
        [TestCase("Attack on Titan v01 - 104th Cadet Corps", "Attack on Titan", 1)]
        [TestCase("(一般コミック) [奥浩哉] いぬやしき 第09巻", "いぬやしき", 9)]
        [TestCase("(成年コミック) [作者] タイトル 第01巻", "タイトル", 1)]
        [TestCase("Bd Fr-Aldebaran-Antares-t6", "Aldebaran-Antares", 6)]
        [TestCase("Highschool of the Dead v01 Uncensored", "Highschool of the Dead", 1)]
        [TestCase("Umineko_When_They_Cry_Episode_3_-_Legend_of_the_Golden_Witch_v01.cbz", "Umineko When They Cry Episode 3 - Legend of the Golden Witch", 1)]
        [TestCase("Tintin - T22 Vol 714 pour Sydney", "Tintin", 22)]
        [TestCase("Les Aventures de Tintin - T22 - Vol 714 pour Sydney", "Les Aventures de Tintin", 22)]
        [TestCase("Spirou et Fantasio T50 - Aux sources du Z", "Spirou et Fantasio", 50)]
        [TestCase("Series Vol. 01 (1 of 3) (2020) (digital)", "Series", 1)]
        [TestCase("Terminator T800 v01", "Terminator T800", 1)]
        [TestCase("Series v01 - (1 of 3)", "Series", 1)]
        [TestCase("Series T100 v02", "Series T100", 2)]
        [TestCase("One Piece T110", "One Piece", 110)]
        [TestCase("いぬやしき第09巻", "いぬやしき", 9)]
        [TestCase("いぬやしき　第09巻", "いぬやしき", 9)]
        [TestCase("Mob Psycho 100b v01", "Mob Psycho 100b", 1)]
        [TestCase("Mob Psycho 100b (2024) v01.cbz", "Mob Psycho 100b (2024)", 1)]
        [TestCase("Series 2b - Title v01", "Series 2b - Title", 1)]
        [TestCase("Series 2b 3巻", "Series 2b", 3)]
        [TestCase("Captain America Vol. 01 - Castaway in Dimension Z (2013) (digital)", "Captain America", 1)]
        [TestCase("Kaiju.No.8.v01.cbz", "Kaiju No 8", 1)]
        [TestCase("VIZ.Media.Kaiju.No.8.Vol.01.2021.MANGA.eBook-PNLS", "Kaiju No 8", 1)]
        [TestCase("VIZ.Media.Kaiju.No.8.Vol_01.2021.MANGA.eBook-PNLS", "Kaiju No 8", 1)]
        [TestCase("VIZ.Media.Kaiju.No.8.B-Side.Vol.01.MANGA.eBook-PNLS", "Kaiju No 8 B-Side", 1)]
        [TestCase("Kaiju No. 8 B-Side v01 (2024) (Digital)", "Kaiju No  8 B-Side", 1)]
        [TestCase("Ranma ½ v01 (2003) (Digital)", "Ranma ½", 1)]
        [TestCase("Fables Vol. 20 - Camelot (2014) (Digital TPB) (Nahga-Empire)", "Fables", 20)]
        [TestCase("The_Flash_Vol._01_-_Move_Forward_(2012)_(digital)_(Minutemen-PhD)", "The Flash", 1)]
        [TestCase("ecriture 新人作家・杉浦李奈の推論 第01巻 [Ekurichuru shinjin sakka sugiura rina no suiron vol 01]", "ecriture 新人作家・杉浦李奈の推論", 1)]
        [TestCase("●特装版●花嫁未満エスケープ 第01巻 [Tokusouban Hanayome miman esukepu vol 01]", "●特装版●花嫁未満エスケープ", 1)]
        [TestCase("기존 제목 제1권", "기존 제목", 1)]
        [TestCase("마귀 제12권 (완결)", "마귀", 12)]
        [TestCase("작품 제01권", "작품", 1)]
        [TestCase("기존 제목 제 1 권", "기존 제목", 1)]
        [TestCase("作品 第 1 巻", "作品", 1)]
        [TestCase("作品 第 1 卷", "作品", 1)]
        [TestCase("海贼王第1卷", "海贼王", 1)]
        [TestCase("NARUTO1권", "NARUTO", 1)]
        [TestCase("테스트소설1권", "테스트소설", 1)]
        [TestCase("作品1巻", "作品", 1)]
        [TestCase("作品1卷", "作品", 1)]
        [TestCase("[완결] 수선전 01권", "수선전", 1)]
        [TestCase("[Group] 작품 01권", "작품", 1)]
        [TestCase("[Group] 作品 01巻", "作品", 1)]
        [TestCase("[Group] 作品 01卷", "作品", 1)]
        [TestCase("NARUTO (1권) (완결)", "NARUTO", 1)]
        [TestCase("NARUTO (1巻)", "NARUTO", 1)]
        [TestCase("NARUTO (1卷)", "NARUTO", 1)]
        [TestCase("NARUTO (Vol. 1)", "NARUTO", 1)]
        [TestCase("NARUTO (Band 1)", "NARUTO", 1)]
        [TestCase("「어서 와, 아빠」 01권.v2", "「어서 와, 아빠」", 1)]
        [TestCase("作品 01巻.v2", "作品", 1)]
        [TestCase("마린블루스 시즌2-1", "마린블루스 시즌2", 1)]
        [TestCase("마린블루스 시즌2-1권", "마린블루스 시즌2", 1)]
        [TestCase("마린블루스 시즌 2-1권", "마린블루스 시즌 2", 1)]
        [TestCase("우주형제 01권", "우주형제", 1)]
        [TestCase("우주형제1권", "우주형제", 1)]
        [TestCase("100話で心折れるスタートアップ Vol. 01 (Digital)", "100話で心折れるスタートアップ", 1)]
        [TestCase("3巻目の作品 Vol. 02", "3巻目の作品", 2)]
        [TestCase("ゴルゴ13-15巻", "ゴルゴ13", 15)]
        [TestCase("[20190304][一般コミック][藤本タツキ] チェンソーマン 1 [ジャンプコミックスDIGITAL][AVIF][DL版] - MangaRoo", "チェンソーマン", 1)]
        [TestCase("[20201104][一般コミック][藤本タツキ] チェンソーマン 9 [ジャンプコミックスDIGITAL][AVIF][DL版] - MangaRoo", "チェンソーマン", 9)]
        [TestCase("[20210104][一般コミック][藤本タツキ] チェンソーマン 10 [ジャンプコミックスDIGITAL][AVIF][DL版] - MangaRoo", "チェンソーマン", 10)]
        [TestCase("[20230104][一般コミック][藤本タツキ] チェンソーマン 13 [ジャンプコミックスDIGITAL][AVIF][DL版][FIXED] - MangaRoo", "チェンソーマン", 13)]
        [TestCase("[20240404][一般コミック][藤本タツキ] チェンソーマン 17 [ジャンプコミックスDIGITAL][UPSCALED][AVIF][DL版] - MangaRoo", "チェンソーマン", 17)]
        [TestCase("(一般コミック) [藤本タツキ] チェンソーマン 5 [DL版]", "チェンソーマン", 5)]
        [TestCase("[一般コミック][藤本タツキ] チェンソーマン 5", "チェンソーマン", 5)]
        [TestCase("チェンソーマン 5 [電子版]", "チェンソーマン", 5)]
        [TestCase("(一般コミック) [藤本タツキ] チェンソーマン 5", "チェンソーマン", 5)]
        [TestCase("チェンソーマン Vol. 10 [DL版]", "チェンソーマン", 10)]
        [TestCase("チェンソーマン Vol.  10 [DL版]", "チェンソーマン", 10)]
        public void should_parse_full_volume_release(string postTitle, string title, int volume)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.VolumeNumbers.Should().Equal(volume);
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeTrue();
        }

        [TestCase("チェンソーマン 10", "チェンソーマン", 10)]
        [TestCase("チェンソーマン 第10話 [DL版]", "チェンソーマン", 10)]
        public void should_not_parse_bare_number_as_volume_without_book_marker(string postTitle, string title, int absoluteChapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().Equal(absoluteChapterNumber);
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("One Piece Chapter 10 [電子版]", "One Piece")]
        [TestCase("One Piece Ch. 10 [DL版]", "One Piece")]
        [TestCase("One Piece #10 [DL版]", "One Piece")]
        [TestCase("One Piece Chapter  10 [電子版]", "One Piece")]
        [TestCase("One Piece Chapters 10 [DL版]", "One Piece")]
        [TestCase("One Piece Chapitre 10 [DL版]", "One Piece")]
        [TestCase("One Piece Issues 10 [電子版]", "One Piece")]
        public void should_not_parse_labelled_number_as_volume(string postTitle, string title)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.SeriesTitle.Should().Be(title);
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("One Piece 1 – 10 [DL版]")]
        [TestCase("One Piece 1 \u2212 10 [DL版]")]
        [TestCase("One Piece Chapter\u00A0 10 [DL版]")]
        [TestCase("One Piece ・ 10 [DL版]")]
        [TestCase("One Piece 1 -  10 [DL版]")]
        [TestCase("チェンソーマン 1 〜 3 [DL版]")]
        public void should_not_parse_number_after_non_japanese_text_as_volume(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result?.FullVolume.Should().BeFalse();
            result?.VolumeNumbers.Should().NotEqual(new[] { 10 }).And.NotEqual(new[] { 3 });
        }

        [TestCase("One Piece (Omnibus Edition) v01 (Digital)", "One Piece", true)]
        [TestCase("Berserk Deluxe Edition v01", "Berserk", true)]
        [TestCase("Dragon Ball (Perfect Edition) T01", "Dragon Ball", true)]
        [TestCase("One Piece Vol. 1 (3-in-1 Edition) (Digital)", "One Piece", true)]
        [TestCase("Monster - The Perfect Edition v01 (Digital)", "Monster -", true)]
        [TestCase("Blacksad - L'Intégrale T01", "Blacksad -", true)]
        [TestCase("Perfect World v01", "Perfect World", false)]
        [TestCase("One Piece v01 (Box Set 1)", "One Piece", false)]
        [TestCase("Berserk v01 (Digital)", "Berserk", false)]
        [TestCase("Highschool of the Dead Uncensored v01", "Highschool of the Dead", false)]
        [TestCase("Berserk Full Contact Edition v01", "Berserk Full Contact Edition", false)]
        public void should_parse_collected_edition(string postTitle, string title, bool collected)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.SeriesTitle.Should().Be(title);
            result.VolumeNumbers.Should().Equal(1);
            result.CollectedEdition.Should().Be(collected);
        }

        [TestCase("Chainsaw Man - Digital Colored Comics v01 (2022) (Colored Council)", "Chainsaw Man", true)]
        [TestCase("Chainsaw Man (Official Colored) v01", "Chainsaw Man", true)]
        [TestCase("One Piece - Full Color Edition v01 (Digital)", "One Piece", true)]
        [TestCase("Dragon Ball Full Color v01", "Dragon Ball", true)]
        [TestCase("ワンピース カラー版 第01巻", "ワンピース", true)]
        [TestCase("The Colored Pencil v01", "The Colored Pencil", false)]
        [TestCase("Colorful v01", "Colorful", false)]
        [TestCase("Chainsaw Man v01 (Digital) (Colored Council)", "Chainsaw Man", false)]
        [TestCase("Blue Lock Full Color Selection v01 (2026) (Digital) (Stick)", "Blue Lock Full Color Selection", false)]
        [TestCase("魔都精兵のスレイブ セミカラー版 第01巻", "魔都精兵のスレイブ", true)]
        [TestCase("ワンピース フルカラー版 第01巻", "ワンピース", true)]
        [TestCase("Dragon_Ball_Full_Color_v01", "Dragon Ball", true)]
        [TestCase("Dragon Ball Full Color Vol-01", "Dragon Ball", true)]
        [TestCase("Chainsaw_Man_-_Digital_Colored_Comics_v01", "Chainsaw Man", true)]
        public void should_parse_colored_edition(string postTitle, string title, bool colored)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.SeriesTitle.Should().Be(title);
            result.VolumeNumbers.Should().Equal(1);
            result.ColoredEdition.Should().Be(colored);
        }

        [TestCase("Chainsaw Man v01 Full Color.cbz", true)]
        [TestCase("Chainsaw Man v01 (Full Color).cbz", true)]
        [TestCase("【Full Color】Chainsaw Man v01", true)]
        [TestCase("Chainsaw_Man_-_Digital_Colored_Comics_v01.cbz", true)]
        [TestCase("Chainsaw_Man_v01_Full__Color.cbz", true)]
        [TestCase("Blue Lock Full Color Selection v01.cbz", false)]
        [TestCase("Chainsaw Man v01.cbz", false)]
        public void should_detect_colored_edition(string title, bool colored)
        {
            Parser.Parser.IsColoredEdition(title).Should().Be(colored);
        }

        [TestCase("Chainsaw Man v01-08,071-097 (2020-2021) (Digital) (danke-repack+LuCaZ)", "Chainsaw Man", 1, 8, 71, 97)]
        [TestCase("Dandadan v01-17 + 148-224 (2022-2026) (Digital) (1r0n)", "Dandadan", 1, 17, 148, 224)]
        [TestCase("The Babe at My Back Has Her Eye on Me. I'm Done For. v01-02,014-028 (2025-2026) (Digital) (nao)", "The Babe at My Back Has Her Eye on Me  I'm Done For", 1, 2, 14, 28)]
        [TestCase("Series Title v01 + 010-011 (Digital)", "Series Title", 1, 1, 10, 11)]
        [TestCase("Series Title v01-03 ＋ 020-025", "Series Title", 1, 3, 20, 25)]
        [TestCase("Series Title v01-03 + 020", "Series Title", 1, 3, 20, 20)]
        [TestCase("One Piece v100,1001 (Digital)", "One Piece", 100, 100, 1001, 1001)]
        [TestCase("Series Title v01, 1001", "Series Title", 1, 1, 1001, 1001)]
        [TestCase("Killer's Familia 001-009 as v01-02 + 010-011 (Digital-Compilation) (Oak)", "Killer's Familia", 1, 2, 10, 11)]
        [TestCase("Escaping Overwork Via My Stalker 001-006 as v01 + 007-010 (Digital-Compilation) (Oak)", "Escaping Overwork Via My Stalker", 1, 1, 7, 10)]
        [TestCase("(一般コミック)[龍幸伸] ダンダダン 第19巻～第25巻 ＋ 第207話～第246話", "ダンダダン", 19, 25, 207, 246)]
        [TestCase("ダンダダン 第01-05巻 + 第040-045話", "ダンダダン", 1, 5, 40, 45)]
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

        [TestCase("One Piece v01 & v05")]
        [TestCase("One Piece v01-v03 & v05")]
        [TestCase("One Piece Vol. 1 & 2")]
        [TestCase("One Piece v01+v02")]
        [TestCase("Series Title Vol 1, 3, 5")]
        [TestCase("Series Title v01, 02")]
        [TestCase("Series Title v01-08 (2020-2021) (Digital)")]
        [TestCase("Series Title v01 + 001-1001 (Digital)")]
        [TestCase("One Piece v099,100,101 (Digital)")]
        [TestCase("Series Title v001,002")]
        public void should_not_parse_pack_chapters_for_volume_lists(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle).PackChapterNumbers.Should().BeEmpty();
        }

        [Test]
        public void should_expand_pack_chapter_range_ending_in_decimal()
        {
            var result = Parser.Parser.ParseTitle("The Dragon's Sacrificial Bride - A Cursed Girl Beloved as a Soulmate v01 + 005-007.6 (Digital-Compilation) (Oak)");

            result.VolumeNumbers.Should().Equal(1);
            result.PackChapterNumbers.Should().Equal(5m, 6m, 7m, 7.6m);
        }

        [Test]
        public void should_expand_pack_chapter_range_starting_with_decimal()
        {
            var result = Parser.Parser.ParseTitle("The Dragon's Sacrificial Bride v01 + 005.5-007.6 (Digital-Compilation) (Oak)");

            result.PackChapterNumbers.Should().Equal(5.5m, 6m, 7m, 7.6m);
        }

        [Test]
        public void should_parse_single_chapter_pack_range()
        {
            Parser.Parser.ParseTitle("Series Title v01 + 020-020 (Digital)").PackChapterNumbers.Should().Equal(20m);
        }

        [TestCase("Killer's Familia 001-009 as v01-02 (Digital-Compilation) (Oak)", "Killer's Familia", new[] { 1, 2 })]
        [TestCase("Escaping Overwork Via My Stalker 001-006 as v01 (Digital-Compilation) (Oak)", "Escaping Overwork Via My Stalker", new[] { 1 })]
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
        [TestCase("ワンピース 第1-10巻", "ワンピース", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 })]
        [TestCase("進撃の巨人 第1~34巻", "進撃の巨人", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34 })]
        [TestCase("[Group] Series T01-03 (Digital)", "Series", new[] { 1, 2, 3 })]
        [TestCase("[Unpaid Ferryman] Solo Leveling v01-11 (2021-2025) (Digital) (LuCaZ)", "Solo Leveling", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 })]
        [TestCase("Batman - The Jiro Kuwata Batmanga v01-03 (2014-2016) (Digital) (danke-Empire)", "Batman - The Jiro Kuwata Batmanga", new[] { 1, 2, 3 })]
        [TestCase("Manga-Zip.APP-Taichi Kun Ni Ezuke Saretemasu vol 01-07.rar", "Taichi Kun Ni Ezuke Saretemasu", new[] { 1, 2, 3, 4, 5, 6, 7 })]
        [TestCase("Solo Leveling v01, v12 (Digital) (LuCaZ)", "Solo Leveling", new[] { 1, 12 })]
        [TestCase("[Group] Berserk Vol 1, 3, 5 (Digital)", "Berserk", new[] { 1, 3, 5 })]
        [TestCase("One Piece (v01-v05,v46,v64-66) (2003-2006) (Digital) (AnHeroGold-Empire)", "One Piece", new[] { 1, 2, 3, 4, 5, 46, 64, 65, 66 })]
        [TestCase("Berserk v01-03, v05 (Digital)", "Berserk", new[] { 1, 2, 3, 5 })]
        [TestCase("Berserk v01-03, 300dpi (Scan)", "Berserk", new[] { 1, 2, 3 })]
        [TestCase("Series Vol. 5-6", "Series", new[] { 5, 6 })]
        [TestCase("Spy x Family Band 12-13 (Digital).cbz", "Spy x Family", new[] { 12, 13 })]
        [TestCase("Naruto Tomo 71-72 (Digital).cbz", "Naruto", new[] { 71, 72 })]
        [TestCase("Spy x Family Band 12-Band 13.cbz", "Spy x Family", new[] { 12, 13 })]
        [TestCase("One Piece v01 – v05 (Digital)", "One Piece", new[] { 1, 2, 3, 4, 5 })]
        [TestCase("One Piece v01 to v05", "One Piece", new[] { 1, 2, 3, 4, 5 })]
        [TestCase("Slime Vol. 1 to 13 (Digital) (1r0n)", "Slime", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13 })]
        [TestCase("One Piece T01 à T05 (Digital) FRENCH", "One Piece", new[] { 1, 2, 3, 4, 5 })]
        [TestCase("Naruto Band 1 bis 3 (Digital) German", "Naruto", new[] { 1, 2, 3 })]
        [TestCase("One Piece Vol. 1 & 2", "One Piece", new[] { 1, 2 })]
        [TestCase("One Piece v01+v02", "One Piece", new[] { 1, 2 })]
        [TestCase("Slime Volumes 1-13", "Slime", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13 })]
        [TestCase("Naruto Bände 1-3", "Naruto", new[] { 1, 2, 3 })]
        [TestCase("Solo Leveling Books 1-4", "Solo Leveling", new[] { 1, 2, 3, 4 })]
        [TestCase("나 혼자만 레벨업 1-5권", "나 혼자만 레벨업", new[] { 1, 2, 3, 4, 5 })]
        [TestCase("一拳超人 第1-5卷", "一拳超人", new[] { 1, 2, 3, 4, 5 })]
        [TestCase("One Piece v01 & v05", "One Piece", new[] { 1, 5 })]
        [TestCase("One Piece v01 & v03 & v05", "One Piece", new[] { 1, 3, 5 })]
        [TestCase("One Piece v01-v03 & v05", "One Piece", new[] { 1, 2, 3, 5 })]
        [TestCase("Dandadan v01-17 + 148-224 (2022-2026) (Digital) (1r0n)", "Dandadan", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17 })]
        [TestCase("スライム倒して300年、知らないうちにレベルMAXになってました 1-3巻", "スライム倒して300年、知らないうちにレベルMAXになってました", new[] { 1, 2, 3 })]
        [TestCase("Series 2b Volumes 1-3", "Series 2b", new[] { 1, 2, 3 })]
        [TestCase("チェンソーマン 第01-22巻 [Chensoman vol 01-22]", "チェンソーマン", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22 })]
        [TestCase("聖樹のパン 第01-12巻 [Masaki no Pan vol 01-12]", "聖樹のパン", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 })]
        [TestCase("ミステリー民俗学者 八雲樹 第01-02巻 [Mystery Minzoku Gakusha Yakumo Itsuki Vol 01-02]", "ミステリー民俗学者 八雲樹", new[] { 1, 2 })]
        [TestCase("ジャイアントお嬢様 第01‐03巻 [コミック][EPUB][DL版] - MangaEpub", "ジャイアントお嬢様", new[] { 1, 2, 3 })]
        [TestCase("ドルフィン 第01-14、17巻 [Dolphin vol 01-14、17]", "ドルフィン", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 17 })]
        [TestCase("すいんぐ!! 第01- 05巻 [Swing!! vol 01-05]", "すいんぐ!!", new[] { 1, 2, 3, 4, 5 })]
        [TestCase("ダンダダン 第19巻～第25巻", "ダンダダン", new[] { 19, 20, 21, 22, 23, 24, 25 })]
        [TestCase("Chainsaw Man - Digital Colored Comics v01-11 (2022) (Colored Council)", "Chainsaw Man", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 })]
        [TestCase("One Piece v099,100,101 (Digital)", "One Piece", new[] { 99, 100, 101 })]
        [TestCase("Series Title v099,100", "Series Title", new[] { 99, 100 })]
        [TestCase("Series Title v098,100巻", "Series Title", new[] { 98, 100 })]
        [TestCase("Series Title v098,100 권", "Series Title", new[] { 98, 100 })]
        [TestCase("名探偵コナン 第098,100卷 (2020)", "名探偵コナン", new[] { 98, 100 })]
        [TestCase("名探偵コナン 第098,100卷 (2020) [Digital]", "名探偵コナン", new[] { 98, 100 })]
        [TestCase("One Piece v01,03,05 (Digital)", "One Piece", new[] { 1, 3, 5 })]
        [TestCase("Series Title v001,002", "Series Title", new[] { 1, 2 })]
        [TestCase("One Piece v098 & v100 (Digital)", "One Piece", new[] { 98, 100 })]
        [TestCase("名探偵コナン 第098、100巻", "名探偵コナン", new[] { 98, 100 })]
        [TestCase("名探偵コナン 第098,100巻", "名探偵コナン", new[] { 98, 100 })]
        [TestCase("名探偵コナン 第098,100卷", "名探偵コナン", new[] { 98, 100 })]
        [TestCase("名探偵コナン 第098,100 巻", "名探偵コナン", new[] { 98, 100 })]
        [TestCase("名探偵コナン 第098、100卷", "名探偵コナン", new[] { 98, 100 })]
        [TestCase("명탐정 코난 098,100권", "명탐정 코난", new[] { 98, 100 })]
        [TestCase("명탐정 코난 제98,100권", "명탐정 코난", new[] { 98, 100 })]
        [TestCase("One Piece v001 & v005 (Digital)", "One Piece", new[] { 1, 5 })]
        [TestCase("One Piece v001, v005 (Digital)", "One Piece", new[] { 1, 5 })]
        [TestCase("기존 제목 제1권～제3권", "기존 제목", new[] { 1, 2, 3 })]
        [TestCase("作品 第1卷～第3卷", "作品", new[] { 1, 2, 3 })]
        [TestCase("작품 제1권—제3권", "작품", new[] { 1, 2, 3 })]
        [TestCase("작품 제1권–제3권", "작품", new[] { 1, 2, 3 })]
        [TestCase("작품 제1 권-3 권", "작품", new[] { 1, 2, 3 })]
        [TestCase("作品 第1 巻-3 巻", "作品", new[] { 1, 2, 3 })]
        [TestCase("작품 1권-3권", "작품", new[] { 1, 2, 3 })]
        [TestCase("NARUTO1권-3권", "NARUTO", new[] { 1, 2, 3 })]
        [TestCase("우주형제 1권-3권", "우주형제", new[] { 1, 2, 3 })]
        [TestCase("우주형제1권-3권", "우주형제", new[] { 1, 2, 3 })]
        [TestCase("나루토 1 권-3 권", "나루토", new[] { 1, 2, 3 })]
        [TestCase("나루토 제 1권-3권", "나루토", new[] { 1, 2, 3 })]
        [TestCase("나루토 제1권-제 3권", "나루토", new[] { 1, 2, 3 })]
        [TestCase("作品 1巻-3巻", "作品", new[] { 1, 2, 3 })]
        [TestCase("作品 1卷-3卷", "作品", new[] { 1, 2, 3 })]
        [TestCase("별의 여행 1권~10권", "별의 여행", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 })]
        [TestCase("작품 01—03권", "작품", new[] { 1, 2, 3 })]
        [TestCase("作品 01—03巻", "作品", new[] { 1, 2, 3 })]
        [TestCase("별의 여행 (1~3권)", "별의 여행", new[] { 1, 2, 3 })]
        [TestCase("作品 (1~3巻)", "作品", new[] { 1, 2, 3 })]
        [TestCase("Series Vol. 1 - Vol. 3", "Series", new[] { 1, 2, 3 })]
        [TestCase("Series (v01-v03)", "Series", new[] { 1, 2, 3 })]
        [TestCase("Series Title Vol.01-03 C2C (Digital)", "Series Title", new[] { 1, 2, 3 })]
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

        [TestCase("Solo Leveling (2021-2026) (Digital) (1r0n)")]
        [TestCase("Solo Leveling {2021-2023} {Digital} {Tapas} {4str0}")]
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
