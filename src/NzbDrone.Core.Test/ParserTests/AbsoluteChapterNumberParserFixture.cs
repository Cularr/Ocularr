using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class AbsoluteChapterNumberParserFixture : CoreTest
    {
        [TestCase("[SubDESU]_Show_One_07_(1280x720)_[6B7FD717]", "Show One", 7, 0, 0)]
        [TestCase("[Chihiro]_Show!!_-_06_[848x480][859EEAFA]", "Show!!", 6, 0, 0)]
        [TestCase("[Commie]_Some_Sequential_Show_-_11_[65F220B4]", "Some Sequential Show", 11, 0, 0)]
        [TestCase("[Underwater]_Some_Sequential_Show_-_12_(ScanHD)_[5C7BC4F9]", "Some Sequential Show", 12, 0, 0)]
        [TestCase("[Commie]_Some_Sequential_Show_-_15_[E76552EA]", "Some Sequential Show", 15, 0, 0)]
        [TestCase("[HorribleSubs]_Some_Sequential_Show_-_33_[ScanHD]", "Some Sequential Show", 33, 0, 0)]
        [TestCase("[HorribleSubs]_Some_Sequential_Show_-_145_[ScanHD]", "Some Sequential Show", 145, 0, 0)]
        [TestCase("[HorribleSubs] Some Sequential Show - 13 [ScanFHD].cbz", "Some Sequential Show", 13, 0, 0)]
        [TestCase("[Doremi].Some.Sequential.Show.8.Go!.31.[1280x720].[C65D4B1F].cbz", "Some Sequential Show 8 Go!", 31, 0, 0)]
        [TestCase("[K-F] Some Sequential Show 214", "Some Sequential Show", 214, 0, 0)]
        [TestCase("Some Sequential Show - 031 - The Resolution to Kill [Lunar].cbr", "Some Sequential Show", 31, 0, 0)]
        [TestCase("Some Sequential Show - 031 - The Resolution to Kill [Lunar]", "Some Sequential Show", 31, 0, 0)]
        [TestCase("[ACX]Some Sequential Show 01 Role Play [Kosaka] [9C57891E].cbz", "Some Sequential Show", 1, 0, 0)]
        [TestCase("[SFW-sage] Some Sequential Show S3 - 12 [ScanHD][D07C91FC]", "Some Sequential Show S3", 12, 0, 0)]
        [TestCase("Some_Sequential_Show_c66_time_is_money_part_one_marking_time", "Some Sequential Show", 66, 0, 0)]
        [TestCase("[Underwater-FFF] No Series Title No Life - 01 (ScanHD) [27AAA0A0].cbz", "No Series Title No Life", 1, 0, 0)]
        [TestCase("[FroZen] Series Title - 23 [Retail][7F6170E6]", "Series Title", 23, 0, 0)]
        [TestCase("[Commie] Series Title - 32 [0BA19D5B]", "Series Title", 32, 0, 0)]
        [TestCase("[Doki]Series Title - 07 (1280x720) [80AF7DDE]", "Series Title", 7, 0, 0)]
        [TestCase("[HorribleSubs] Series Title - 32 [ScanSD]", "Series Title", 32, 0, 0)]
        [TestCase("[CR] Series Title - 004 [ScanSD][48CE2D0F]", "Series Title", 4, 0, 0)]
        [TestCase("[Chibiki] Series Title!! - 42 [ScanSD][7A4FC77B]", "Series Title!!", 42, 0, 0)]
        [TestCase("[HorribleSubs] Series Title - 32 [ScanFHD]", "Series Title", 32, 0, 0)]
        [TestCase("[HorribleSubs] Series Title! V2 - 07 [ScanHD]", "Series Title! V2", 7, 0, 0)]
        [TestCase("[DeadFish] Series Title - 09v2 [ScanHD]", "Series Title", 9, 0, 0)]
        [TestCase("[Underwater-FFF] Series Title - 01 (ScanHD) [27AAA0A0]", "Series Title", 1, 0, 0)]
        [TestCase("[S-T-D] Series Title! - 06 (1280x720) [59B3F2EA].cbz", "Series Title!", 6, 0, 0)]
        [TestCase("Series Title - 010 (ScanHD) [27AAA0A0].cbz", "Series Title", 10, 0, 0)]
        [TestCase("The Eminence in Shadow c001", "The Eminence in Shadow", 1, 0, 0)]
        [TestCase("The Eminence in Shadow c001.cbz", "The Eminence in Shadow", 1, 0, 0)]
        [TestCase("The Eminence in Shadow Ch. 001", "The Eminence in Shadow", 1, 0, 0)]
        [TestCase("The Eminence in Shadow - Chapter 001", "The Eminence in Shadow", 1, 0, 0)]
        [TestCase("Kaiju No. 8 - Chapter 129 (Digital) (MangaRead) (English)", "Kaiju No  8", 129, 0, 0)]
        [TestCase("Kaiju No. 8 Ch. 129", "Kaiju No  8", 129, 0, 0)]
        [TestCase("Mob Psycho 100 - Chapter 012 (Digital) (MangaRead) (English)", "Mob Psycho 100", 12, 0, 0)]
        [TestCase("[Rose Squad] Romance 101 - Ch.037 [en]", "Romance 101", 37, 0, 0)]
        [TestCase("Eyeshield 21 c026", "Eyeshield 21", 26, 0, 0)]
        [TestCase("Nano Machine c.332", "Nano Machine", 332, 0, 0)]
        [TestCase("Nano Machine - c.332", "Nano Machine", 332, 0, 0)]
        [TestCase("Nano_Machine_c.332", "Nano Machine", 332, 0, 0)]
        [TestCase("Initial_Series_Title - 01 Retail - Central Sequential", "Initial Series Title", 1, 0, 0)]
        [TestCase("Initial_Series_Title_-_01(Retail)_-_(Central_Sequential)[5AF6F1E4].cbz", "Initial Series Title", 1, 0, 0)]
        [TestCase("Initial_Series_Title_-_02(Retail)_-_(Central_Sequential)[0CA65F00].cbz", "Initial Series Title", 2, 0, 0)]
        [TestCase("Initial_Series_Title - 03 Retail - Central Sequential", "Initial Series Title", 3, 0, 0)]
        [TestCase("Initial_Series_Title_-_03(Retail)_-_(Central_Sequential)[629BD592].cbz", "Initial Series Title", 3, 0, 0)]
        [TestCase("Initial_Series_Title - 14 Retail - Central Sequential", "Initial Series Title", 14, 0, 0)]
        [TestCase("Initial_Series_Title_-_14(Retail)_-_(Central_Sequential)[0183D922].cbz", "Initial Series Title", 14, 0, 0)]

        // [TestCase("Initial D - 4th Stage Ep 01.cbz", "Initial D - 4th Stage", 1, 0, 0)]
        [TestCase("[ChihiroDesuYo].Series.Title.-.09.1280x720.[24CCE81D]", "Series Title", 9, 0, 0)]
        [TestCase("Series Title - 001 - Fairy Tail", "Series Title", 001, 0, 0)]
        [TestCase("Series Title - 049 - The Day of Fated Meeting", "Series Title", 049, 0, 0)]
        [TestCase("Series Title - 050 - Special Request Watch Out for the Guy You Like!", "Series Title", 050, 0, 0)]
        [TestCase("Series Title - 099 - Natsu vs. Gildarts", "Series Title", 099, 0, 0)]
        [TestCase("Series Title - 100 - Mest", "Series Title", 100, 0, 0)]

        // [TestCase("Fairy Tail - 101 - Mest", "Fairy Tail", 101, 0, 0)] //This gets caught up in the 'see' numbering
        [TestCase("[Exiled-Destiny] Series Title Ch.01 (D2201EC5).cbz", "Series Title", 1, 0, 0)]
        [TestCase("[Commie] Series Title - 23 [5396CA24].cbz", "Series Title", 23, 0, 0)]
        [TestCase("[FFF] Series Title - 01 [1FB538B5].cbz", "Series Title", 1, 0, 0)]
        [TestCase("[Hatsuyuki]Series_Title-01[1280x720][122E6EF8]", "Series Title", 1, 0, 0)]
        [TestCase("[CBM]_Series_Title_-_11_-_511_Kinderheim_[6C70C4E4].cbz", "Series Title", 11, 0, 0)]
        [TestCase("[HorribleSubs] Series Title 2 - 05 [ScanHD].cbz", "Series Title 2", 5, 0, 0)]
        [TestCase("[Commie] Series Title 2 - 05 [FCE4D070].cbz", "Series Title 2", 5, 0, 0)]
        [TestCase("[DRONE]Series.Title.100", "Series Title", 100, 0, 0)]
        [TestCase("[RlsGrp]Series.Title.2010.V01C01.001.Scan-HD", "Series Title 2010", 1, 1, 1)]
        [TestCase("Series Title - 130 - Found You, Gohan! Harsh Training in the Kaioshin Realm! [Baaro][ScanHD][5A1AD35B].cbz", "Series Title", 130, 0, 0)]
        [TestCase("Series Title - 131 - A Merged Super-Warrior Is Born, His Name Is Gotenks!! [Baaro][ScanHD][32E03F96].cbz", "Series Title", 131, 0, 0)]
        [TestCase("[HorribleSubs] Series Title - 01 [ScanFHD]", "Series Title", 1, 0, 0)]
        [TestCase("[Jumonji-Giri]_[F-B]_Series_Title_Chap04_(0b0e2c10).cbz", "Series Title", 4, 0, 0)]
        [TestCase("[Jumonji-Giri]_[F-B]_Series_Title_Ch08_(8246e542).cbz", "Series Title", 8, 0, 0)]
        [TestCase("Knights Series Title - 01 [ScanFHD eng].cbz", "Knights Series Title", 1, 0, 0)]
        [TestCase("Series Title (2010) {01} Chapter Title (1).Scan-HD", "Series Title (2010)", 1, 0, 0)]
        [TestCase("[HorribleSubs] Series Title - 20 [ScanHD].cbz", "Series Title", 20, 0, 0)]
        [TestCase("[Hatsuyuki] Series Title (2014) - 017 (115) [1280x720][B2CFBC0F]", "Series Title (2014)", 17, 0, 0)]
        [TestCase("[Hatsuyuki] Series Title (2014) - 018 (116) [1280x720][C4A3B16E]", "Series Title (2014)", 18, 0, 0)]
        [TestCase("Series Title (2014) - 39 (137) [v2][ScanHD][Unison Fansub]", "Series Title (2014)", 39, 0, 0)]
        [TestCase("[HorribleSubs] Series Title 21 - 101 [ScanSD].cbz", "Series Title 21", 101, 0, 0)]
        [TestCase("[Cthuyuu].Series.Title.-.03.[ScanHD][8AD82C3A]", "Series Title", 3, 0, 0)]

        // [TestCase("Series.Title.-.03.(1280x720)", "Series Title", 3, 0, 0)]
        [TestCase("[Cthuyuu] Series Title - 03 [ScanHD][8AD82C3A]", "Series Title", 3, 0, 0)]
        [TestCase("Series Title Chapter 56 [VOSTFR V2][ScanHD]-Mystic Z-Team", "Series Title", 56, 0, 0)]
        [TestCase("[Mystic Z-Team] Series Title Chapter 69 [VOSTFR_Finale][ScanFHD].cbz", "Series Title", 69, 0, 0)]
        [TestCase("[Shark-Raws] Series Title #957 (NBN 1280x720).cbz", "Series Title", 957, 0, 0)]
        [TestCase("Series Title Ch06 ScanHD.cbz", "Series Title", 6, 0, 0)]
        [TestCase("Series Title 2018 ch06 ScanHD.cbz", "Series Title 2018", 6, 0, 0)]
        [TestCase("Series Title 2018 06 ScanHD.cbz", "Series Title 2018", 6, 0, 0)]
        [TestCase("Series Title Ch14 VOSTFR [ScanFHD] [HardSub] Yass'Kun", "Series Title", 14, 0, 0)]
        [TestCase("To Another Series III - Chapter 5 VOSTFR (ScanFHD)", "To Another Series III", 5, 0, 0)]
        [TestCase("[Prout] Show;Title 0 - Chapter 5 VOSTFR (Retail 1920x1080)", "Show;Title 0", 5, 0, 0)]
        [TestCase("[BakedFish] Some Show [Sequential] - 01 [ScanHD].cbz", "Some Show [Sequential]", 1, 0, 0)]
        [TestCase("Abc x Abc (2011) - 141 - Magician [KaiDubs] [ScanFHD]", "Abc x Abc (2011)", 141, 0, 0)]
        [TestCase("Abc Abc 484 VOSTFR par Abc-Abc (1280*720) - version MQ", "Abc Abc", 484, 0, 0)]
        [TestCase("Abc - Abc Abc Abc - 107 VOSTFR par Fansub-Miracle Sharingan (1920x1080) - HQ_Draft", "Abc - Abc Abc Abc", 107, 0, 0)]
        [TestCase("Abc Abc Abc Abc Chapter 10 VOSTFR (1920x1080) Miracle Sharingan Fansub - Team - (à suivre)", "Abc Abc Abc Abc", 10, 0, 0)]
        [TestCase("[Glenn] Series! 3 - 11 (ScanFHD)[C34B2B3B].cbz", "Series! 3", 11, 0, 0)]
        [TestCase("SeriesTitle.C1135.Lasst.den.Mond.am.Himmel.stehen.GERMAN.ScanFHD.Digital-Group", "SeriesTitle", 1135, 0, 0)]
        [TestCase("SeriesTitle Ch1135 Lasst den Mond am Himmel stehen GERMAN ScanFHD Digital-Group", "SeriesTitle", 1135, 0, 0)]
        [TestCase("SeriesTitle.C1206.In.seinen.Augen.2022.GERMAN.ScanFHD.Digital-Group", "SeriesTitle", 1206, 0, 0)]
        [TestCase("SeriesTitle Chap1206 In seinen Augen 2022 GERMAN ScanFHD Digital-Group", "SeriesTitle", 1206, 0, 0)]
        [TestCase("Series.Title.C195.Zurueck.auf.die.Grand.Line.UNCUT.German.1999.Scan.RetailSD-Group", "Series Title", 195, 0, 0)]
        [TestCase("[HorribleSubs] Series 100 - 07 [ScanFHD].cbz", "Series 100", 7, 0, 0)]
        [TestCase("[HorribleSubs] Series 100 V2 - 07 [ScanFHD].cbz", "Series 100 V2", 7, 0, 0)]
        [TestCase("[abc] Adventure Series: 30 [Digital][CBZ][ScanHD][abc]", "Adventure Series:", 30, 0, 0)]
        [TestCase("[XKsub] Series Title V2 [05][ScanFHD][CHS&CHT&JPN]", "Series Title V2", 5, 0, 0)]
        [TestCase("[Cheetah-Raws] Super Long Sequential - 1000 (YTV 1280x720)", "Super Long Sequential", 1000, 0, 0)]
        [TestCase("[DameDesuYo] Another Sequential With Special Naming (Volume 2) - 33 (1280x720) [42A12A76].cbz", "Another Sequential With Special Naming", 33, 2, 0)]
        [TestCase("[SubsPlease] Sequential Title 300-nen, With Even More Title - 01 (ScanFHD) [8DE44442]", "Sequential Title 300-nen, With Even More Title", 1, 0, 0)]
        [TestCase("[Chihiro] Sequential Title 300-nen, With Even More Title 02 [ScanHD][031FA533]", "Sequential Title 300-nen, With Even More Title", 2, 0, 0)]
        [TestCase("[BakeSubs] 86 - 01 [ScanFHD][D40A9E55].cbz", "86", 1, 0, 0)]
        [TestCase("Sequential Title the Final - 09 (2021) [SubsPlease] [Digital] [ScanFHD]", "Sequential Title the Final", 9, 0, 0)]
        [TestCase("Sequential Title V21 999", "Sequential Title V21", 999, 0, 0)]
        [TestCase("Sequential Title V21 1000", "Sequential Title V21", 1000, 0, 0)]
        [TestCase("[HatSubs] Sequential Title 1004 [E63F2984].cbz", "Sequential Title", 1004, 0, 0)]
        [TestCase("Sequential Title 100 V3 - 01 (ScanFHD) [5A493522]", "Sequential Title 100 V3", 1, 0, 0)]
        [TestCase("[SubsPlease] Sequential Title 100 V3 - 01 (ScanFHD) [5A493522]", "Sequential Title 100 V3", 1, 0, 0)]
        [TestCase("[CameEsp] Another Sequential 100 - Another 100 Sequential - 01 [ScanHD][ESP-ENG][cbz]", "Another Sequential 100 - Another 100 Sequential", 1, 0, 0)]
        [TestCase("[SubsPlease] Another Sequential 100 - Another 100 Sequential - 01 (ScanFHD) [4E6B4518].cbz", "Another Sequential 100 - Another 100 Sequential", 1, 0, 0)]
        [TestCase("Some show 69. Blm (29.10.2023) ScanFHD Digital #turkseed", "Some show", 69, 0, 0)]
        [TestCase("Soap opera 01 BLM(01.11.2023) ScanFHD Scan", "Soap opera", 1, 0, 0)]
        [TestCase("Turkish show 60.Bolum (31.01.2023) ScanHD Digital", "Turkish show", 60, 0, 0)]
        [TestCase("Different show 1. Bölüm (23.10.2023) ScanHD Digital", "Different show", 1, 0, 0)]
        [TestCase("Dubbed show 79.BLM Sezon Finali(25.06.2023) ScanHD Digital", "Dubbed show", 79, 0, 0)]
        [TestCase("Exclusive BLM Documentary with no false positives Ch03.ScanFHD.Digital", "Exclusive BLM Documentary with no false positives", 3, 0, 0)]
        [TestCase("[SubsPlease] Title de Series V2 - 03 (ScanSD) [63501322]", "Title de Series V2", 3, 0, 0)]
        [TestCase("[Naruto-Kun.Hu] Dr Series - 21 [ScanFHD]", "Dr Series", 21, 0, 0)]
        [TestCase("[Naruto-Kun.Hu] Series Title - 12 [ScanFHD].cbz", "Series Title", 12, 0, 0)]
        [TestCase("[Naruto-Kun.Hu] Sequential Triangle - 08 [ScanFHD].cbz", "Sequential Triangle", 8, 0, 0)]
        [TestCase("[Mystic Z-Team] Series Title Super - Chapter 013 VF - Non-censuré [ScanHD].cbz", "Series Title Super", 13, 0, 0)]
        [TestCase("Series Title Kai Capítulo 13 Audio Latino", "Series Title Kai", 13, 0, 0)]
        [TestCase("Series_Title_2_[01]_[AniLibria_TV]_[Digital_ScanFHD]", "Series Title 2", 1, 0, 0)]
        [TestCase("[SubsPlease] Series Title - 100 Years Quest - 01 (ScanFHD) [1107F3A9].cbz", "Series Title - 100 Years Quest", 1, 0, 0)]
        [TestCase("[SubsPlease] Series Title 100 Years Quest - 01 (ScanFHD) [1107F3A9].cbz", "Series Title 100 Years Quest", 1, 0, 0)]
        [TestCase("[Dae-P9] Sequential Series - 05 - Vol01C05 - Marrying by Contesting (Retail ScanFHD) [5BCD56B8]", "Sequential Series", 5, 1, 5)]
        [TestCase("[Kaleido-subs] Animation - 12 (V01C12) - (Digital ScanFHD) [1ADD8F6D]", "Animation", 12, 1, 12)]
        [TestCase("[Eclipse] Sci-Fi Saga - Issue#7 [ScanHD].cbz", "Sci-Fi Saga", 7, 0, 0)]
        [TestCase("[Leviathan] Detective Case - #006 [VF] [Digital].cbz", "Detective Case", 6, 0, 0)]
        [TestCase("Superhero Epic #4 [GroupX].cbz", "Superhero Epic", 4, 0, 0)]
        [TestCase("[Doki] Romance Story - Issue#2 [ScanFHD].cbz", "Romance Story", 2, 0, 0)]
        [TestCase("[MangaDex] Isekai Adventure - #55 [Digital].cbz", "Isekai Adventure", 55, 0, 0)]
        [TestCase("Action Comic #008 [GroupY] [ScanFHD].cbz", "Action Comic", 8, 0, 0)]
        [TestCase("[AnimeTime] Post-Apocalyptic - Issue#12 [VF] [Digital].cbz", "Post-Apocalyptic", 12, 0, 0)]
        [TestCase("[SubsPlease] Space Opera - #001 (V01C01) [ScanFHD].cbz", "Space Opera", 1, 1, 1)]
        [TestCase("[Commie] Cyberpunk - #6 - Episode 6 [Digital].cbz", "Cyberpunk", 6, 0, 0)]
        [TestCase("Legend Of Heroes #003 [GroupZ].cbz", "Legend Of Heroes", 3, 0, 0)]
        [TestCase("[Elysium] Mystery Case - Issue#004 [VF] [ScanHD].cbz", "Mystery Case", 4, 0, 0)]
        [TestCase("[Nanodesu] Thriller Series - #007 [Digital].cbz", "Thriller Series", 7, 0, 0)]
        [TestCase("No Group Tag #10 [Digital].cbz", "No Group Tag", 10, 0, 0)]
        [TestCase("[RandomGroup] Series Title - #1 - Pilot [ScanFHD].cbz", "Series Title", 1, 0, 0)]
        [TestCase("[MangaBox] Horror Tales - Issue#008 [Retail].cbz", "Horror Tales", 8, 0, 0)]
        [TestCase("Series_Title_Issue#99 [AniLibria_TV].cbz", "Series Title", 99, 0, 0)]
        [TestCase("[SubsPlease] Series Title - #200 [ScanFHD].cbz", "Series Title", 200, 0, 0)]
        [TestCase("[Doki] Romance Story - #002.5 [ScanFHD].cbz", "Romance Story", 2.5, 0, 0)]

        [TestCase("[第42話]ワンピース", "ワンピース", 42, 0, 0)]
        [TestCase("[第1話]進撃の巨人", "進撃の巨人", 1, 0, 0)]
        [TestCase("[第123話]鬼滅の刃", "鬼滅の刃", 123, 0, 0)]
        [TestCase("[第001話]NARUTO", "NARUTO", 1, 0, 0)]
        [TestCase("【第42話】ワンピース", "ワンピース", 42, 0, 0)]
        [TestCase("[42話]ワンピース", "ワンピース", 42, 0, 0)]
        [TestCase("[1話]進撃の巨人", "進撃の巨人", 1, 0, 0)]
        [TestCase("[999話]鬼滅の刃", "鬼滅の刃", 999, 0, 0)]
        [TestCase("[翻訳組][ワンピース][第42話]", "ワンピース", 42, 0, 0)]
        [TestCase("[Fansub][進撃の巨人][第1話]", "進撃の巨人", 1, 0, 0)]
        [TestCase("[GroupName][第42話] Title.cbz", "Title", 42, 0, 0)]
        [TestCase("ワンピース 第42話", "ワンピース", 42, 0, 0)]
        [TestCase("進撃の巨人 第1話", "進撃の巨人", 1, 0, 0)]
        [TestCase("NARUTO_第100話", "NARUTO", 100, 0, 0)]
        [TestCase("鬼滅の刃-第255話", "鬼滅の刃", 255, 0, 0)]
        [TestCase("系列 第12回 (Digital)", "系列", 12, 0, 0)]
        [TestCase("漫画 第2回戦 第12話", "漫画 第2回戦", 12, 0, 0)]
        [TestCase("One Piece 1194", "One Piece", 1194, 0, 0)]
        [TestCase("One Piece 1190 (Digital)", "One Piece", 1190, 0, 0)]
        [TestCase("Solo Leveling 179 (2022) (Digital) (LuCaZ)", "Solo Leveling", 179, 0, 0)]
        [TestCase("The Scanlated Series 012", "The Scanlated Series", 12, 0, 0)]
        [TestCase("Saga.054.2018.Digital.Comic.eBook-Empire", "Saga", 54, 0, 0)]
        [TestCase("Capes_004__2026___Digital___Zone-Empire_", "Capes", 4, 0, 0)]
        [TestCase("Kagurabachi - Chapter 12.5", "Kagurabachi", 12.5, 0, 0)]
        [TestCase("Kagurabachi - c012.5", "Kagurabachi", 12.5, 0, 0)]
        [TestCase("Example Manga Ch.12.0", "Example Manga", 12, 0, 0)]
        [TestCase("Example Manga Ch.12.50", "Example Manga", 12.5, 0, 0)]
        [TestCase("Kagurabachi Ch. 78.6 [Group]", "Kagurabachi", 78.6, 0, 0)]
        [TestCase("One Piece - Capítulo 1050 [ES]", "One Piece", 1050, 0, 0)]
        [TestCase("Red Cap 001 (2020) (Digital) (Zone-Empire)", "Red Cap", 1, 0, 0)]
        [TestCase("Kagurabachi c012.5v2 [Group].cbz", "Kagurabachi", 12.5, 0, 0)]
        [TestCase("Kingdom - 012 - 100 Years Later [Group]", "Kingdom", 12, 0, 0)]
        [TestCase("Kedouin Makoto - Corpse Party Musume, Chapter 12", "Kedouin Makoto - Corpse Party Musume,", 12, 0, 0)]
        [TestCase("Kedouin Makoto - Corpse Party Musume, Chapter 12 [Dametrans][v2]", "Kedouin Makoto - Corpse Party Musume,", 12, 0, 0)]
        [TestCase("Umineko no Naku Koro ni - Episode 3 - Banquet of the Golden Witch #02.cbz", "Umineko no Naku Koro ni - Episode 3 - Banquet of the Golden Witch", 2, 0, 0)]
        [TestCase("Манга Глава 2", "Манга", 2, 0, 0)]
        [TestCase("Blade Runner 2019 - Ch. 1.pdf", "Blade Runner 2019", 1, 0, 0)]
        [TestCase("[BAA]_Darker_than_Black_c7.zip", "Darker than Black", 7, 0, 0)]
        [TestCase("Tenjou_Tenge_c106[MT].zip", "Tenjou Tenge", 106, 0, 0)]
        [TestCase("Knights of Sidonia c000 (S2 LE BD Omake - BLAME!) [Habanero Scans]", "Knights of Sidonia", 0, 0, 0)]
        [TestCase("Goblin Slayer Side Story - Year One 025.5", "Goblin Slayer Side Story - Year One", 25.5, 0, 0)]
        [TestCase("Goblin Slayer - Brand New Day 006.5 (2019) (Digital) (danke-Empire)", "Goblin Slayer - Brand New Day", 6.5, 0, 0)]
        [TestCase("[PROzess]Kimi_ha_midara_na_Boku_no_Joou_-_Ch01", "Kimi ha midara na Boku no Joou", 1, 0, 0)]
        [TestCase("Corpse Party -The Anthology- Sachikos game of love Hysteric Birthday 2U Chapter 01", "Corpse Party -The Anthology- Sachikos game of love Hysteric Birthday 2U", 1, 0, 0)]
        [TestCase("Momo The Blood Taker - Chapter 027 Violent Emotion.cbz", "Momo The Blood Taker", 27, 0, 0)]
        [TestCase("Kiss x Sis - Ch.15 - The Angst of a 15 Year Old Boy.cbz", "Kiss x Sis", 15, 0, 0)]
        [TestCase("Green Worldz - Chapter 112 Final Chapter (End).cbz", "Green Worldz", 112, 0, 0)]
        [TestCase("Kodoja #001 (March 2016)", "Kodoja", 1, 0, 0)]
        [TestCase("Boku No Kokoro No Yabai Yatsu - Chapter 054 I Prayed At The Shrine (V0).cbz", "Boku No Kokoro No Yabai Yatsu", 54, 0, 0)]
        [TestCase("Please Go Home, Akutsu-San! - Chapter 038.5 - Volume Announcement.cbz", "Please Go Home, Akutsu-San!", 38.5, 0, 0)]
        [TestCase("The Duke of Death and His Black Maid - Ch. 177 - The Ball (3).cbz", "The Duke of Death and His Black Maid", 177, 0, 0)]
        [TestCase("Kaiju No. 8 036 (2021) (Digital)", "Kaiju No  8", 36, 0, 0)]
        [TestCase("It's Witching Time! 001 (Digital) (Anonymous1234)", "It's Witching Time!", 1, 0, 0)]
        [TestCase("Kiss x Sis - Ch.00 - Let's Start from 0.cbz", "Kiss x Sis", 0, 0, 0)]
        [TestCase("Tomogui Kyoushitsu - Chapter 006 Game 005 - Fingernails On Right Hand (Part 002).cbz", "Tomogui Kyoushitsu", 6, 0, 0)]
        [TestCase("자유록 13회#2", "자유록", 13, 0, 0)]
        [TestCase("Series - Ch 1 - Not Ch but Chaos", "Series", 1, 0, 0)]
        [TestCase("Batman & Robin the Teen Wonder #0", "Batman & Robin the Teen Wonder", 0, 0, 0)]
        [TestCase("Scott Pilgrim 01 - Scott Pilgrim's Precious Little Life (2004)", "Scott Pilgrim", 1, 0, 0)]
        [TestCase("Amazing Man Comics issue #25", "Amazing Man Comics", 25, 0, 0)]
        [TestCase("Batman Beyond 02 (of 6) (1999)", "Batman Beyond", 2, 0, 0)]
        [TestCase("Invincible 033.5 - Marvel Team-Up 14 (2006) (digital) (Minutemen-Slayer)", "Invincible", 33.5, 0, 0)]
        [TestCase("Batman Beyond 2.0 001 (2013)", "Batman Beyond 2 0", 1, 0, 0)]
        [TestCase("Cyberpunk 2077 - Your Voice #01", "Cyberpunk 2077 - Your Voice", 1, 0, 0)]
        [TestCase("Cyberpunk 2077 #01", "Cyberpunk 2077", 1, 0, 0)]
        [TestCase("Demon 012 (Sep 1973) c2c", "Demon", 12, 0, 0)]
        [TestCase("Invincible 052 (c2c) (2008) (Minutemen-TheCouple)", "Invincible", 52, 0, 0)]
        [TestCase("Batman.150.2024.Hybrid.Comic.eBook-BitBook", "Batman", 150, 0, 0)]
        [TestCase("One_Piece_123.cbz", "One Piece", 123, 0, 0)]
        [TestCase("Beelzebub_172_RHS.zip", "Beelzebub", 172, 0, 0)]
        [TestCase("Uncle_Scrooge_005__Legacy_465_", "Uncle Scrooge", 5, 0, 0)]
        [TestCase("Hinamatsuri Chp 12", "Hinamatsuri", 12, 0, 0)]
        [TestCase("Hinamatsuri Chp. 1 (c1fi7)", "Hinamatsuri", 1, 0, 0)]
        [TestCase("Giant Ojou-sama - Ch. 33.5 - Volume 04 Bonus Chapter", "Giant Ojou-sama", 33.5, 0, 0)]
        [TestCase("Getsuyoubi no Tawawa - Ch. 001 - Ai-chan, Part 1", "Getsuyoubi no Tawawa", 1, 0, 0)]
        [TestCase("Batman v2016 #001 (2016)", "Batman", 1, 0, 0)]
        [TestCase("Batgirl V2000 #57", "Batgirl", 57, 0, 0)]
        [TestCase("Teen Titans v1 038 (1972) (c2c).cbr", "Teen Titans", 38, 0, 0)]
        [TestCase("X-Men v1 #201 (September 2007).cbz", "X-Men", 201, 0, 0)]
        [TestCase("Spider-Man 2099 v1 001 (1992)", "Spider-Man 2099", 1, 0, 0)]
        [TestCase("Noblesse - Episode 406 (52 Pages).7z", "Noblesse", 406, 0, 0)]
        [TestCase("Batman Wayne Family Adventures - Ep. 014 - Moving In", "Batman Wayne Family Adventures", 14, 0, 0)]
        [TestCase("Initial D - 4th Stage Ep 02.cbz", "Initial D - 4th Stage", 2, 0, 0)]
        [TestCase("Mission Impossible Vol.TBD Ch.3", "Mission Impossible", 3, 0, 0)]
        [TestCase("Kimetsu no Yaiba - Digital Colored Comics c162 Three Victorious Stars.cbz", "Kimetsu no Yaiba", 162, 0, 0)]
        [TestCase("Umineko When They Cry Episode 3 - 05", "Umineko When They Cry Episode 3", 5, 0, 0)]
        [TestCase("Noblesse - Episode 406 (c2c).cbz", "Noblesse", 406, 0, 0)]
        [TestCase("Noblesse_-_Episode_406.cbz", "Noblesse", 406, 0, 0)]
        [TestCase("2000 AD 0366 [1984-04-28]", "2000 AD", 366, 0, 0)]
        [TestCase("Detective Comics 027 [1939-05-01].cbz", "Detective Comics", 27, 0, 0)]
        [TestCase("Superman 024 (09-10 1943)", "Superman", 24, 0, 0)]
        [TestCase("Action Comics 0001 (06-1938)", "Action Comics", 1, 0, 0)]
        [TestCase("Action Comics 0001 ctc (06-1938)", "Action Comics", 1, 0, 0)]
        [TestCase("Detective Comics 509 36p ctc (12-1981) flattermann.cbr", "Detective Comics", 509, 0, 0)]
        [TestCase("Detective Comics 509 ctc (12-1981) flattermann.cbr", "Detective Comics", 509, 0, 0)]
        [TestCase("Batman (1 of 3)", "Batman", 1, 0, 0)]
        [TestCase("Watchmen (1 of 12) (1986)", "Watchmen", 1, 0, 0)]
        [TestCase("Watchmen 01 (of 12) (1986)", "Watchmen", 1, 0, 0)]
        [TestCase("Watchmen 01 of 12 (1986) (digital).cbr", "Watchmen", 1, 0, 0)]
        [TestCase("Batman 1 of 3", "Batman", 1, 0, 0)]
        [TestCase("Batman_Beyond_02_of_06_(1999).cbz", "Batman Beyond", 2, 0, 0)]
        [TestCase("漫画 第25话", "漫画", 25, 0, 0)]
        [TestCase("某某漫画 第25话 标题", "某某漫画", 25, 0, 0)]
        [TestCase("漫画第25話", "漫画", 25, 0, 0)]
        [TestCase("나혼자만 레벨업 1화", "나혼자만 레벨업", 1, 0, 0)]
        [TestCase("การ์ตูน ตอนที่ 5", "การ์ตูน", 5, 0, 0)]
        [TestCase("Beelzebub 153.5b.cbz", "Beelzebub", 153.5, 0, 0)]
        [TestCase("Series 2b #3", "Series 2b", 3, 0, 0)]
        [TestCase("Hulk 003 (2014) (2 covers) (c2c) (Digi-Hybrid) (SBK-EMPIRE-HD)", "Hulk", 3, 0, 0)]
        [TestCase("The.Amazing.Spider-man.v1.396.c2c.1994.RedRyder", "The Amazing Spider-man v1", 396, 0, 0)]
        [TestCase("Usagi Yojimbo v01 037 (1993, 2012 DH edition) (digital) (Son of Ultron-Empire)", "Usagi Yojimbo v01", 37, 0, 0)]
        [TestCase("DC.Comics-Absolute.Batman.No.05.2025.HYBRID.COMIC", "Absolute Batman", 5, 0, 0)]
        [TestCase("Marvel-Iron.Man.1998.No.88.2008.HYBRID.COMIC", "Iron Man", 88, 0, 0)]
        [TestCase("Image.Comics-The.Department.Of.Truth.No.31.2025.HYBRID.COMIC", "The Department Of Truth", 31, 0, 0)]
        [TestCase("The.Walking.Dead.No.118.2025.SWEDiSH.HYBRiD.COMiC", "The Walking Dead", 118, 0, 0)]
        [TestCase("Batgirl.Vol.2.No.2.Oct.2008.Comic.eBook-aAF", "Batgirl", 2, 0, 0)]
        [TestCase("VIZ.Media.Kaiju.No.8.Chap.050.2021.MANGA.eBook-PNLS", "Kaiju No 8", 50, 0, 0)]
        [TestCase("Batman v2016 001 (2016)", "Batman", 1, 0, 0)]
        [TestCase("Captain America Vol.2005 24 (January, 2007)", "Captain America", 24, 0, 0)]
        [TestCase("something is killing the children v2019 026 november 2022", "something is killing the children", 26, 0, 0)]
        [TestCase("Kaiju.No.8.c050", "Kaiju No 8", 50, 0, 0)]
        [TestCase("Kaiju No. 8 c050 (2024)", "Kaiju No  8", 50, 0, 0)]
        [TestCase("The Amazing Spider-Man No. 263 Facsimile Edition 001 (2025) (c2c) (digital) (Marika-Empire)", "The Amazing Spider-Man No  263 Facsimile Edition", 1, 0, 0)]
        [TestCase("The.Amazing.Spider-Man.No.263.Facsimile.Edition.001.2025.c2c.digital.Marika-Empire", "The Amazing Spider-Man No 263 Facsimile Edition", 1, 0, 0)]
        [TestCase("X-Men No. 138 Facsimile Edition 001 [2025] [c2c] [digital] [Marika-Empire]", "X-Men No  138 Facsimile Edition", 1, 0, 0)]
        [TestCase("Detective Comics No.947", "Detective Comics", 947, 0, 0)]
        [TestCase("Detective Comics No. 947 (2016) (Digital) (Zone-Empire)", "Detective Comics", 947, 0, 0)]
        [TestCase("Detective Comics No.947 September 2016", "Detective Comics", 947, 0, 0)]
        [TestCase("Batgirl Vol 4 No 13 Dec 2012 SCAN Comic eBook-iNTENSiTY", "Batgirl", 13, 0, 0)]
        [TestCase("Avengers Assemble Annual No 1 Feb 2013 SCAN Comic eBook-iNTENSiTY", "Avengers Assemble Annual", 1, 0, 0)]
        [TestCase("X-Men 92 No.10", "X-Men 92", 10, 0, 0)]
        [TestCase("Kaiju No. 8 B-Side 001", "Kaiju No  8 B-Side", 1, 0, 0)]
        [TestCase("Wizard #1½", "Wizard", 1.5, 0, 0)]
        [TestCase("X-Men 013½ (1992) (Digital)", "X-Men", 13.5, 0, 0)]
        [TestCase("X-Men #½ (1998)", "X-Men", 0.5, 0, 0)]
        [TestCase("Gen13 #¾ (1994)", "Gen13", 0.75, 0, 0)]
        [TestCase("Wolverine #-1", "Wolverine", -1, 0, 0)]
        [TestCase("Deadpool Issue -005", "Deadpool", -5, 0, 0)]
        [TestCase("Wolverine.#-1.(1997).(Digital)", "Wolverine", -1, 0, 0)]
        [TestCase("Deadpool.Issue.-005.(1997)", "Deadpool", -5, 0, 0)]
        [TestCase("Wolverine #-10", "Wolverine", 10, 0, 0)]
        [TestCase("Area-51 052.cbz", "Area-51", 52, 0, 0)]
        [TestCase("Ben-10 011.cbz", "Ben-10", 11, 0, 0)]
        [TestCase("Batman-89 001.cbz", "Batman-89", 1, 0, 0)]

        // [TestCase("", "", 0, 0, 0)]
        [TestCase("작품명 제007화", "작품명", 7, 0, 0)]
        [TestCase("[Group] 작품 10.5화", "작품", 10.5, 0, 0)]
        [TestCase("[Group] 作品 10.5話", "作品", 10.5, 0, 0)]
        [TestCase("[Group] 나루토 01화.v2", "나루토", 1, 0, 0)]
        [TestCase("[Group] 作品 01話.v2", "作品", 1, 0, 0)]
        [TestCase("[Group] 작품 10.5화.v2", "작품", 10.5, 0, 0)]
        [TestCase("우주형제 01화", "우주형제", 1, 0, 0)]
        [TestCase("우주형제1화", "우주형제", 1, 0, 0)]
        [TestCase("大正処女御伽話 第1話", "大正処女御伽話", 1, 0, 0)]
        [TestCase("천일야화 제1화", "천일야화", 1, 0, 0)]
        [TestCase("천일야화 제 1화", "천일야화", 1, 0, 0)]
        [TestCase("별의 여행 - 제10.5화", "별의 여행", 10.5, 0, 0)]
        [TestCase("作品 - 第10.5話", "作品", 10.5, 0, 0)]
        [TestCase("마귀001화", "마귀", 1, 0, 0)]
        [TestCase("海贼王1话", "海贼王", 1, 0, 0)]
        [TestCase("シリーズ 3話", "シリーズ", 3, 0, 0)]
        [TestCase("[Group] 작품 01화", "작품", 1, 0, 0)]
        [TestCase("[Group] 作品 01話", "作品", 1, 0, 0)]
        [TestCase("마린블루스 시즌2-10화", "마린블루스 시즌2", 10, 0, 0)]
        [TestCase("[Group] 나루토 10.5화 [ABCDEF12]", "나루토", 10.5, 0, 0)]
        [TestCase("ゴルゴ13-第100話", "ゴルゴ13", 100, 0, 0)]
        [TestCase("ワンピース 第598話 - 2年後", "ワンピース", 598, 0, 0)]
        [TestCase("[Group] ワンピース 第598話 - 2年後", "ワンピース", 598, 0, 0)]
        [TestCase("Title Ep 5 - Kapitel 3", "Title Ep 5", 3, 0, 0)]
        [TestCase("Title Ep 5 - Chapitre 3", "Title Ep 5", 3, 0, 0)]
        [TestCase("Title Episode 12 - Capitulo 4", "Title Episode 12", 4, 0, 0)]
        [TestCase("Series Title [es] - 012", "Series Title", 12, 0, 0)]
        [TestCase("Series Title [es] - 012 - Chapter Title", "Series Title", 12, 0, 0)]
        [TestCase("Series Title (pt-br) - 012 - Chapter Title", "Series Title", 12, 0, 0)]
        [TestCase("Series Title [zz] - 012 - Chapter Title", "Series Title [zz]", 12, 0, 0)]
        public void should_parse_absolute_numbers(string postTitle, string title, decimal absoluteChapterNumber, int volumeNumber, int chapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.AbsoluteChapterNumbers.Single().Should().Be(absoluteChapterNumber);
            result.VolumeNumbers.Should().Equal(volumeNumber);
            result.ChapterNumbers.SingleOrDefault().Should().Be(chapterNumber);
            result.SeriesTitle.Should().Be(title);
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("[Group] 작품 10화 [ABCDEF12]", "ABCDEF12")]
        [TestCase("[Group] 作品 10話 [ABCDEF12]", "ABCDEF12")]
        [TestCase("[Group] 나루토 10화 [abcdef12]", "abcdef12")]
        [TestCase("[Group] 나루토 01화-10화 [ABCDEF12]", "ABCDEF12")]
        [TestCase("나루토 01~10 [ABCDEF12]", "ABCDEF12")]
        public void should_keep_hash_after_native_chapter(string postTitle, string hash)
        {
            Parser.Parser.ParseTitle(postTitle).ReleaseHash.Should().Be(hash);
        }

        [TestCase("[DeadFish] Another Sequential Show - 01 - Special [Retail][ScanHD]", "Another Sequential Show", 1)]
        [TestCase("[DeadFish] Another Sequential Show - 01 - OVA [Retail][ScanHD]", "Another Sequential Show", 1)]
        [TestCase("[DeadFish] Another Sequential Show - 01 - OVD [Retail][ScanHD]", "Another Sequential Show", 1)]
        public void should_parse_absolute_specials(string postTitle, string title, int absoluteChapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.AbsoluteChapterNumbers.Single().Should().Be(absoluteChapterNumber);
            result.VolumeNumbers.Should().Equal(0);
            result.ChapterNumbers.SingleOrDefault().Should().Be(0);
            result.SeriesTitle.Should().Be(title);
            result.FullVolume.Should().BeFalse();
            result.Special.Should().BeTrue();
        }

        [TestCase("[Underwater] Another OVA - The Other -Karma- (Retail ScanFHD) [3A561D0E].cbz", "Another", 0)]
        [TestCase("[sam] Long Series - NCOP [Retail ScanFHD] [BBC3BC68].cbz", "Long Series", 0)]
        [TestCase("[sam] Long Series - NCED [Retail ScanFHD] [BBC3BC68].cbz", "Long Series", 0)]
        public void should_parse_absolute_specials_without_absolute_number(string postTitle, string title, int absoluteChapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.VolumeNumbers.Should().Equal(0);
            result.ChapterNumbers.Should().BeEmpty();
            result.SeriesTitle.Should().Be(title);
            result.FullVolume.Should().BeFalse();
            result.Special.Should().BeTrue();
        }

        [TestCase("[ANBU-AonE]_SeriesTitle_26-27_[F224EF26].cbr", "SeriesTitle", 26, 27)]
        [TestCase("[Doutei] Some Good, Sequential Show - 01-12 [Retail][ScanHD]", "Some Good, Sequential Show", 1, 12)]
        [TestCase("Series Title (2010) - 01-02-03 - Chapter Title (1) Scan-HD", "Series Title (2010)", 1, 3)]
        [TestCase("Series Title (2010) - V01Ch01-02 (001-002) - Chapter Title (1) Scan-HD v2 [RlsGrp]", "Series Title (2010)", 1, 2)]
        [TestCase("[HorribleSubs] Some Sequential Show!! (01-25) [ScanFHD] (Batch)", "Some Sequential Show!!", 1, 25)]
        [TestCase("Some Sequential Show (2011) Chapter 99-100 [ScanFHD]", "Some Sequential Show (2011)", 99, 100)]
        [TestCase("Some Sequential Show 1-13 (English) [ScanHD]", "Some Sequential Show", 1, 13)]
        [TestCase("Series.Title.Ch01-12.Complete.English.ScanFHD.Retail", "Series Title", 1, 12)]
        [TestCase("[Judas] Some Sequential Show 091-123 [ScanFHD][Multi-Subs]", "Some Sequential Show", 91, 123)]
        [TestCase("[Judas] Some Sequential Show - 091-123 [ScanFHD][Multi-Subs]", "Some Sequential Show", 91, 123)]
        [TestCase("[HorribleSubs] Some Sequential Show 01 - 119 [ScanFHD] [Batch]", "Some Sequential Show", 1, 119)]
        [TestCase("[Erai-raws] Series Title! - 01~10 [ScanFHD][Multiple Subtitle]", "Series Title!", 1, 10)]
        [TestCase("[Erai-raws] Series-Title! 2 - 01~10 [ScanFHD][Multiple Subtitle]", "Series-Title! 2", 1, 10)]
        [TestCase("[Erai-raws] Series Title! - 01 ~ 10 [ScanFHD][Multiple Subtitle]", "Series Title!", 1, 10)]
        [TestCase("[Erai-raws] Series-Title! 2 - 01 ~ 10 [ScanFHD][Multiple Subtitle]", "Series-Title! 2", 1, 10)]
        [TestCase("Series_Title_2_[01-05]_[AniLibria_TV]_[Digital_ScanFHD]", "Series Title 2", 1, 5)]
        [TestCase("[Moxie] One Series - The Country (892-916) (Retail ScanFHD)", "One Series - The Country", 892, 916)]
        [TestCase("[HatSubs] One Series (1017-1088) (Digital ScanFHD)", "One Series", 1017, 1088)]
        [TestCase("[HatSubs] One Series 1017-1088 (Digital ScanFHD)", "One Series", 1017, 1088)]
        [TestCase("[GroupName] Graphic Novel Issues#10-20 [Retail]", "Graphic Novel", 10, 20)]
        [TestCase("[HorribleSubs] Adventure Time - #5~15 [ScanFHD]", "Adventure Time", 5, 15)]
        [TestCase("[LoliHouse] Fantasy Quest - Issues #42-50 [Digital]", "Fantasy Quest", 42, 50)]
        [TestCase("Series_Title_#01-10_[AniLibria_TV]_[ScanFHD]", "Series Title", 1, 10)]
        [TestCase("[Eclipse] Sci-Fi Saga - #100~110 [VF] [Digital]", "Sci-Fi Saga", 100, 110)]
        [TestCase("[Leviathan] Detective Case - #06-12 [ScanHD]", "Detective Case", 6, 12)]
        [TestCase("Superhero Epic #101-110 [GroupX] [ScanFHD]", "Superhero Epic", 101, 110)]
        [TestCase("[Doki] Romance Story - Issue#1~5 [Digital]", "Romance Story", 1, 5)]
        [TestCase("[MangaDex] Isekai Adventure - #55~65 [Retail]", "Isekai Adventure", 55, 65)]
        [TestCase("Action Comic #008-015 [GroupY] [ScanFHD]", "Action Comic", 8, 15)]
        [TestCase("[AnimeTime] Post-Apocalyptic - #12-20 [VF] [Digital]", "Post-Apocalyptic", 12, 20)]
        [TestCase("[SubsPlease] Space Opera - Issues #1-10 (S01) [ScanFHD]", "Space Opera", 1, 10)]
        [TestCase("[Commie] Cyberpunk - #6~15 [Digital]", "Cyberpunk", 6, 15)]
        [TestCase("Legend Of Heroes #003-010 [GroupZ] [ScanHD]", "Legend Of Heroes", 3, 10)]
        [TestCase("[Elysium] Mystery Case - Issue#4-10 [VF] [Digital]", "Mystery Case", 4, 10)]
        [TestCase("[Nanodesu] Thriller Series - #7~20 [ScanFHD]", "Thriller Series", 7, 20)]
        [TestCase("No_Group_Tag_#10-15.cbz", "No Group Tag", 10, 15)]
        [TestCase("[RandomGroup] Series Title - #101-110 [Digital]", "Series Title", 101, 110)]
        [TestCase("[MangaBox] Horror Tales - Issues#99-110 [Retail]", "Horror Tales", 99, 110)]
        [TestCase("[SubsPlease] Series Title! - #200~210 [ScanFHD]", "Series Title!", 200, 210)]

        [TestCase("[翻訳組][ワンピース][第1-5話]", "ワンピース", 1, 5)]
        [TestCase("[Fansub][進撃の巨人][第10~15話]", "進撃の巨人", 10, 15)]
        [TestCase("[GroupName][鬼滅の刃][第01-05話]", "鬼滅の刃", 1, 5)] // Leading zeros
        [TestCase("ワンピース + 第1-5話", "ワンピース", 1, 5)]
        [TestCase("進撃の巨人 + 第10~20話", "進撃の巨人", 10, 20)]
        [TestCase("NARUTO_+_第50-55話", "NARUTO", 50, 55)]
        [TestCase("Batman and the Justice League (01-04) (Dc-Teshirogi) (2017) [Digital-2100] [Manga FR]", "Batman and the Justice League", 1, 4)]
        [TestCase("Solo Leveling [Digital] [Chapter 00-139]", "Solo Leveling", 0, 139)]
        [TestCase("[Group] Title V01 - 01-12 [Digital]", "Title V01", 1, 12)]
        [TestCase("[Group] Title V01 - 01-02 [Digital]", "Title V01", 1, 2)]
        [TestCase("Kagurabachi Ch. 5-6 [Group]", "Kagurabachi", 5, 6)]
        [TestCase("Kagurabachi - Chapter 1-7", "Kagurabachi", 1, 7)]
        [TestCase("Kagurabachi Ch. 1–7", "Kagurabachi", 1, 7)]
        [TestCase("Chainsaw Man - Ch.120 - 125 [Group]", "Chainsaw Man", 120, 125)]
        [TestCase("Kagurabachi Kap. 3-5 [Group]", "Kagurabachi", 3, 5)]
        [TestCase("One Piece Ch. 1000 - 1100 [Group]", "One Piece", 1000, 1100)]
        [TestCase("Saga #12 - 13 (Digital)", "Saga", 12, 13)]
        [TestCase("The Boys #1 - 72 (2006-2012) (Digital) (Group)", "The Boys", 1, 72)]
        [TestCase("Witch Hat Atelier c060 - 061 (Digital) [Group]", "Witch Hat Atelier", 60, 61)]
        [TestCase("The Walking Dead #1 - 6 - Days Gone Bye.cbz", "The Walking Dead", 1, 6)]
        [TestCase("The Walking Dead #1-6 - 2003 (Digital)", "The Walking Dead", 1, 6)]
        [TestCase("One Piece Ch.1000-1002v2 [Group].cbz", "One Piece", 1000, 1002)]
        [TestCase("One Piece Ch.1000 - 1002v2 [Group]", "One Piece", 1000, 1002)]
        [TestCase("Batman #1 - 5v2 (2016)", "Batman", 1, 5)]
        [TestCase("Saga #12–13 (Digital)", "Saga", 12, 13)]
        [TestCase("Kingdom Ch.12 – 13 – Title [Group]", "Kingdom", 12, 13)]
        [TestCase("Title - 001 - 050 Complete", "Title", 1, 50)]
        [TestCase("Série Chapitres 1 à 12 (Digital)", "Série", 1, 12)]
        [TestCase("Serie Kapitel 1 bis 12 (Digital)", "Serie", 1, 12)]
        [TestCase("シリーズ 第1-12話 (Digital)", "シリーズ", 1, 12)]

        [TestCase("마귀 001~100화", "마귀", 1, 100)]
        [TestCase("作品 001~100話", "作品", 1, 100)]
        [TestCase("作品 001~100话", "作品", 1, 100)]
        [TestCase("作品 第1話～第10話", "作品", 1, 10)]
        [TestCase("作品 第1话～第10话", "作品", 1, 10)]
        [TestCase("마귀 제1화～제10화", "마귀", 1, 10)]
        [TestCase("그린월드 Z 번역본 1-112화 [완결] 720px", "그린월드 Z 번역본", 1, 112)]
        [TestCase("Series Season 2 Part 3 10-12화", "Series Season 2 Part 3", 10, 12)]
        [TestCase("Series Chapter 1 - Chapter 100", "Series", 1, 100)]
        [TestCase("Série Chapitre 1 - Chapitre 12", "Série", 1, 12)]
        [TestCase("Serie Kapitel 1 - Kapitel 12", "Serie", 1, 12)]
        [TestCase("Serie Capítulo 1 - Capítulo 12", "Serie", 1, 12)]
        [TestCase("황천의 츠가이 1~10", "황천의 츠가이", 1, 10)]
        [TestCase("作品 1~10", "作品", 1, 10)]
        [TestCase("作品 1話-10話", "作品", 1, 10)]
        [TestCase("作品 1话 - 10话", "作品", 1, 10)]
        [TestCase("마귀 1화-10화", "마귀", 1, 10)]
        [TestCase("마귀1화-10화", "마귀", 1, 10)]
        [TestCase("나루토 제 1화-10화", "나루토", 1, 10)]
        [TestCase("우주형제1화-10화", "우주형제", 1, 10)]
        [TestCase("나루토 1화-제10화", "나루토", 1, 10)]
        [TestCase("나루토 1-제10화", "나루토", 1, 10)]
        [TestCase("作品 1-第10話", "作品", 1, 10)]
        [TestCase("作品 1話-第10話", "作品", 1, 10)]
        [TestCase("作品 第1話-10話", "作品", 1, 10)]
        [TestCase("作品 第1話 — 10話", "作品", 1, 10)]
        [TestCase("작품 제1화-10화", "작품", 1, 10)]

        // [TestCase("", "", 1, 2)]
        public void should_parse_multi_chapter_absolute_numbers(string postTitle, string title, int firstAbsoluteChapterNumber, int lastAbsoluteChapterNumber)
        {
            var absoluteChapterNumbers = Enumerable.Range(firstAbsoluteChapterNumber, lastAbsoluteChapterNumber - firstAbsoluteChapterNumber + 1)
                                                        .ToArray();
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.AbsoluteChapterNumbers.Should().BeEquivalentTo(absoluteChapterNumbers);
            result.SeriesTitle.Should().Be(title);
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("[Vivid] Some Sequential Show V01 [Digital][CBZ][ScanFHD]", "Some Sequential Show", 1)]
        [TestCase("[Group] Title V01 12 13 [Digital]", "Title", 1)]
        [TestCase("[Group] Title V03 10 11 [Digital]", "Title", 3)]
        [TestCase("Sequential, Title? | Japanse Sequential, Title? [Volume 1 + EXTRA] [Retail ScanFHD]", "Sequential, Title | Japanse Sequential, Title", 1)]
        [TestCase("[Judas] Japanse Sequential, Title (Sequential, Title?) (Volume 1) [ScanFHD][Multi-Subs] (Batch)", "Japanse Sequential, Title (Sequential, Title)", 1)]
        [TestCase("[Judas] Japanse Sequential, Title (Sequential, Title?) (Volume 1) [ScanFHD][Multi-Subs] (Batch)", "Japanse Sequential, Title (Sequential, Title)", 1)]
        public void should_parse_sequential_volume_packs(string postTitle, string title, int volumeNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.SeriesTitle.Should().Be(title);
            result.FullVolume.Should().BeTrue();
            result.VolumeNumbers.Should().Equal(volumeNumber);
        }

        [TestCase("[Sequential Time] Series no Mayo - 12.5.cbz", "Series no Mayo", 12)]
        [TestCase("[SubsPlease] Series Title - 26.5.1 (ScanFHD) [29AF1C23].cbz", "Series Title", 26)]
        [TestCase("[HorribleSubs] Show Slayer - 10.5 [ScanFHD].cbz", "Show Slayer", 10)]
        public void should_handle_sequential_recap_numbering(string postTitle, string title, int baseChapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().NotBeEmpty();
            result.AbsoluteChapterNumbers.First().Should().Be(baseChapterNumber + 0.5m);
            result.Special.Should().BeFalse();
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("Series Title 921-928 [English][ScanFHD][onepiecedubb]", "921.cbz", "Series Title", 921)]
        public void should_handle_ambiguously_named_sequential_files_in_batch_release(string releaseName, string filename, string title, int absoluteChapterNumber)
        {
            var result = Parser.Parser.ParsePath(Path.Combine(@"C:\Test".AsOsAgnostic(), releaseName, filename));
            result.Should().NotBeNull();
            result.AbsoluteChapterNumbers.Single().Should().Be(absoluteChapterNumber);
            result.VolumeNumbers.Should().Equal(0);
            result.ChapterNumbers.Should().BeEmpty();
            result.SeriesTitle.Should().Be(title);
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("[Dae-P9] Sequential Series - 05.5 - V00C01 - Marrying by Contesting (Retail ScanFHD) [5BCD56B8]", "Sequential Series", 5, 0, 1)]
        [TestCase("[Thighs] Sequential Reincarnation - 17.5 (V00C01) (Retail ScanFHD) [A6E2110E]", "Sequential Reincarnation", 17, 0, 1)]
        [TestCase("[sam] Sequential - 15.5 (V00C01) [Retail ScanFHD] [3E8D676D]", "Sequential", 15, 0, 1)]
        [TestCase("[Kaleido-subs] Sky Series - 07.5 (V00C01) - (Retail ScanFHD) [A548C980].cbz", "Sky Series", 7, 0, 1)]
        public void should_parse_absolute_followed_by_standard_as_standard(string releaseName, string title, int baseAbsoluteChapter, int volumeNumber, int chapterNumber)
        {
            var result = Parser.Parser.ParseTitle(releaseName);

            result.Should().NotBeNull();
            result.ChapterNumbers.Should().HaveCount(1);
            result.VolumeNumbers.Should().Equal(volumeNumber);
            result.ChapterNumbers.First().Should().Be(chapterNumber);
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().NotBeEmpty();
            result.AbsoluteChapterNumbers.First().Should().Be(baseAbsoluteChapter + 0.5m);
            result.Special.Should().BeFalse();
            result.FullVolume.Should().BeFalse();
        }
    }
}
