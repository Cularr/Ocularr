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
        [TestCase("[Commie]_Series_Title_-_11_[65F220B4]", "Series Title", 11, 0, 0)]
        [TestCase("[Underwater]_Series_Title_-_12_(ScanHD)_[5C7BC4F9]", "Series Title", 12, 0, 0)]
        [TestCase("[Commie]_Series_Title_-_15_[E76552EA]", "Series Title", 15, 0, 0)]
        [TestCase("[HorribleSubs]_Series_Title_-_33_[ScanHD]", "Series Title", 33, 0, 0)]
        [TestCase("[HorribleSubs]_Series_Title_-_145_[ScanHD]", "Series Title", 145, 0, 0)]
        [TestCase("[HorribleSubs] Series Title - 13 [ScanFHD].cbz", "Series Title", 13, 0, 0)]
        [TestCase("[Doremi].Series.Title.8.Go!.31.[1280x720].[C65D4B1F].cbz", "Series Title 8 Go!", 31, 0, 0)]
        [TestCase("[K-F] Series Title 214", "Series Title", 214, 0, 0)]
        [TestCase("Series Title - 031 - Chapter Title [Lunar].cbr", "Series Title", 31, 0, 0)]
        [TestCase("Series Title - 031 - Chapter Title [Lunar]", "Series Title", 31, 0, 0)]
        [TestCase("[ACX]Series Title 01 Role Play [Kosaka] [9C57891E].cbz", "Series Title", 1, 0, 0)]
        [TestCase("[SFW-sage] Series Title S3 - 12 [ScanHD][D07C91FC]", "Series Title S3", 12, 0, 0)]
        [TestCase("Series_Title_c66_time_is_money_part_one_marking_time", "Series Title", 66, 0, 0)]
        [TestCase("[Underwater-FFF] Series Title - 01 (ScanHD) [27AAA0A0].cbz", "Series Title", 1, 0, 0)]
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
        [TestCase("The Series Title c001", "The Series Title", 1, 0, 0)]
        [TestCase("The Series Title c001.cbz", "The Series Title", 1, 0, 0)]
        [TestCase("The Series Title Ch. 001", "The Series Title", 1, 0, 0)]
        [TestCase("The Series Title - Chapter 001", "The Series Title", 1, 0, 0)]
        [TestCase("Series No. 3 - Chapter 129 (Digital) (MangaRead) (English)", "Series No  3", 129, 0, 0)]
        [TestCase("Series No. 3 Ch. 129", "Series No  3", 129, 0, 0)]
        [TestCase("Series Title 100 - Chapter 012 (Digital) (MangaRead) (English)", "Series Title 100", 12, 0, 0)]
        [TestCase("[Rose Squad] Series Title 101 - Ch.037 [en]", "Series Title 101", 37, 0, 0)]
        [TestCase("Series Title 21 c026", "Series Title 21", 26, 0, 0)]
        [TestCase("Series Title c.332", "Series Title", 332, 0, 0)]
        [TestCase("Series Title - c.332", "Series Title", 332, 0, 0)]
        [TestCase("Series_Title_c.332", "Series Title", 332, 0, 0)]
        [TestCase("Initial_Series_Title - 01 Retail - Central Sequential", "Initial Series Title", 1, 0, 0)]
        [TestCase("Initial_Series_Title_-_01(Retail)_-_(Central_Sequential)[5AF6F1E4].cbz", "Initial Series Title", 1, 0, 0)]
        [TestCase("Initial_Series_Title_-_02(Retail)_-_(Central_Sequential)[0CA65F00].cbz", "Initial Series Title", 2, 0, 0)]
        [TestCase("Initial_Series_Title - 03 Retail - Central Sequential", "Initial Series Title", 3, 0, 0)]
        [TestCase("Initial_Series_Title_-_03(Retail)_-_(Central_Sequential)[629BD592].cbz", "Initial Series Title", 3, 0, 0)]
        [TestCase("Initial_Series_Title - 14 Retail - Central Sequential", "Initial Series Title", 14, 0, 0)]
        [TestCase("Initial_Series_Title_-_14(Retail)_-_(Central_Sequential)[0183D922].cbz", "Initial Series Title", 14, 0, 0)]

        // [TestCase("Series Title - 4th Chapter Title Ep 01.cbz", "Series Title - 4th Chapter Title", 1, 0, 0)]
        [TestCase("[ChihiroDesuYo].Series.Title.-.09.1280x720.[24CCE81D]", "Series Title", 9, 0, 0)]
        [TestCase("Series Title - 001 - Chapter Title", "Series Title", 001, 0, 0)]
        [TestCase("Series Title - 049 - Chapter Title", "Series Title", 049, 0, 0)]
        [TestCase("Series Title - 050 - Chapter Title!", "Series Title", 050, 0, 0)]
        [TestCase("Series Title - 099 - Chapter Title", "Series Title", 099, 0, 0)]
        [TestCase("Series Title - 100 - Chapter Title", "Series Title", 100, 0, 0)]

        // [TestCase("Series Title - 101 - Chapter Title", "Series Title", 101, 0, 0)] //This gets caught up in the 'see' numbering
        [TestCase("[Exiled-Destiny] Series Title Ch.01 (D2201EC5).cbz", "Series Title", 1, 0, 0)]
        [TestCase("[Commie] Series Title - 23 [5396CA24].cbz", "Series Title", 23, 0, 0)]
        [TestCase("[FFF] Series Title - 01 [1FB538B5].cbz", "Series Title", 1, 0, 0)]
        [TestCase("[Hatsuyuki]Series_Title-01[1280x720][122E6EF8]", "Series Title", 1, 0, 0)]
        [TestCase("[CBM]_Series_Title_-_11_-_511_Chapter_Title_[6C70C4E4].cbz", "Series Title", 11, 0, 0)]
        [TestCase("[HorribleSubs] Series Title 2 - 05 [ScanHD].cbz", "Series Title 2", 5, 0, 0)]
        [TestCase("[Commie] Series Title 2 - 05 [FCE4D070].cbz", "Series Title 2", 5, 0, 0)]
        [TestCase("[DRONE]Series.Title.100", "Series Title", 100, 0, 0)]
        [TestCase("[RlsGrp]Series.Title.2010.V01C01.001.Scan-HD", "Series Title 2010", 1, 1, 1)]
        [TestCase("Series Title - 130 - Chapter, Title! Chapter Title! [Baaro][ScanHD][5A1AD35B].cbz", "Series Title", 130, 0, 0)]
        [TestCase("Series Title - 131 - Chapter Title, Again!! [Baaro][ScanHD][32E03F96].cbz", "Series Title", 131, 0, 0)]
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
        [TestCase("Series Title Chapter 56 [VOSTFR V2][ScanHD]-Mystic X-Men", "Series Title", 56, 0, 0)]
        [TestCase("[Mystic X-Men] Series Title Chapter 69 [VOSTFR_Finale][ScanFHD].cbz", "Series Title", 69, 0, 0)]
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
        [TestCase("Series.Title.C195.Chapter.Title.UNCUT.German.1999.Scan.RetailSD-Group", "Series Title", 195, 0, 0)]
        [TestCase("[HorribleSubs] Series 100 - 07 [ScanFHD].cbz", "Series 100", 7, 0, 0)]
        [TestCase("[HorribleSubs] Series 100 V2 - 07 [ScanFHD].cbz", "Series 100 V2", 7, 0, 0)]
        [TestCase("[abc] Adventure Series: 30 [Digital][CBZ][ScanHD][abc]", "Adventure Series:", 30, 0, 0)]
        [TestCase("[XKsub] Series Title V2 [05][ScanFHD][CHS&CHT&JPN]", "Series Title V2", 5, 0, 0)]
        [TestCase("[Cheetah-Raws] Super Long Sequential - 1000 (YTV 1280x720)", "Super Long Sequential", 1000, 0, 0)]
        [TestCase("[DameDesuYo] Another Sequential With Special Naming (Volume 2) - 33 (1280x720) [42A12A76].cbz", "Another Sequential With Special Naming", 33, 2, 0)]
        [TestCase("[SubsPlease] Series Title 300-nen, With Even More Title - 01 (ScanFHD) [8DE44442]", "Series Title 300-nen, With Even More Title", 1, 0, 0)]
        [TestCase("[Chihiro] Series Title 300-nen, With Even More Title 02 [ScanHD][031FA533]", "Series Title 300-nen, With Even More Title", 2, 0, 0)]
        [TestCase("[BakeSubs] 12 - 01 [ScanFHD][D40A9E55].cbz", "12", 1, 0, 0)]
        [TestCase("Series Title the Final - 09 (2021) [SubsPlease] [Digital] [ScanFHD]", "Series Title the Final", 9, 0, 0)]
        [TestCase("Series Title V21 999", "Series Title V21", 999, 0, 0)]
        [TestCase("Series Title V21 1000", "Series Title V21", 1000, 0, 0)]
        [TestCase("[HatSubs] Series Title 1004 [E63F2984].cbz", "Series Title", 1004, 0, 0)]
        [TestCase("Series Title 100 V3 - 01 (ScanFHD) [5A493522]", "Series Title 100 V3", 1, 0, 0)]
        [TestCase("[SubsPlease] Series Title 100 V3 - 01 (ScanFHD) [5A493522]", "Series Title 100 V3", 1, 0, 0)]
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
        [TestCase("[Mystic X-Men] Series Title Super - Chapter 013 VF - Non-censuré [ScanHD].cbz", "Series Title Super", 13, 0, 0)]
        [TestCase("Series Title Kai Capítulo 13 Audio Latino", "Series Title Kai", 13, 0, 0)]
        [TestCase("Series_Title_2_[01]_[AniLibria_TV]_[Digital_ScanFHD]", "Series Title 2", 1, 0, 0)]
        [TestCase("[SubsPlease] Series Title - 100 Chapter Title - 01 (ScanFHD) [1107F3A9].cbz", "Series Title - 100 Chapter Title", 1, 0, 0)]
        [TestCase("[SubsPlease] Series Title 100 Chapter Title - 01 (ScanFHD) [1107F3A9].cbz", "Series Title 100 Chapter Title", 1, 0, 0)]
        [TestCase("[Dae-P9] Series Title - 05 - Vol01C05 - Chapter Title (Retail ScanFHD) [5BCD56B8]", "Series Title", 5, 1, 5)]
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

        [TestCase("[第42話]シリーズタイトル", "シリーズタイトル", 42, 0, 0)]
        [TestCase("[第1話]シリーズタイトル", "シリーズタイトル", 1, 0, 0)]
        [TestCase("[第123話]シリーズタイトル", "シリーズタイトル", 123, 0, 0)]
        [TestCase("[第001話]SERIESTITLE", "SERIESTITLE", 1, 0, 0)]
        [TestCase("【第42話】シリーズタイトル", "シリーズタイトル", 42, 0, 0)]
        [TestCase("[42話]シリーズタイトル", "シリーズタイトル", 42, 0, 0)]
        [TestCase("[1話]シリーズタイトル", "シリーズタイトル", 1, 0, 0)]
        [TestCase("[999話]シリーズタイトル", "シリーズタイトル", 999, 0, 0)]
        [TestCase("[翻訳組][シリーズタイトル][第42話]", "シリーズタイトル", 42, 0, 0)]
        [TestCase("[Fansub][シリーズタイトル][第1話]", "シリーズタイトル", 1, 0, 0)]
        [TestCase("[GroupName][第42話] Title.cbz", "Title", 42, 0, 0)]
        [TestCase("シリーズタイトル 第42話", "シリーズタイトル", 42, 0, 0)]
        [TestCase("シリーズタイトル 第1話", "シリーズタイトル", 1, 0, 0)]
        [TestCase("SERIESTITLE_第100話", "SERIESTITLE", 100, 0, 0)]
        [TestCase("シリーズタイトル-第255話", "シリーズタイトル", 255, 0, 0)]
        [TestCase("系列 第12回 (Digital)", "系列", 12, 0, 0)]
        [TestCase("漫画 第2回戦 第12話", "漫画 第2回戦", 12, 0, 0)]
        [TestCase("Series Title 1194", "Series Title", 1194, 0, 0)]
        [TestCase("Series Title 1190 (Digital)", "Series Title", 1190, 0, 0)]
        [TestCase("Series Title 179 (2022) (Digital) (LuCaZ)", "Series Title", 179, 0, 0)]
        [TestCase("The Scanlated Series 012", "The Scanlated Series", 12, 0, 0)]
        [TestCase("Series.Title.054.2018.Digital.Comic.eBook-Empire", "Series Title", 54, 0, 0)]
        [TestCase("Series_Title_004__2026___Digital___Zone-Empire_", "Series Title", 4, 0, 0)]
        [TestCase("Series Title - Chapter 12.5", "Series Title", 12.5, 0, 0)]
        [TestCase("Series Title - c012.5", "Series Title", 12.5, 0, 0)]
        [TestCase("Example Manga Ch.12.0", "Example Manga", 12, 0, 0)]
        [TestCase("Example Manga Ch.12.50", "Example Manga", 12.5, 0, 0)]
        [TestCase("Series Title Ch. 78.6 [Group]", "Series Title", 78.6, 0, 0)]
        [TestCase("Series Title - Capítulo 1050 [ES]", "Series Title", 1050, 0, 0)]
        [TestCase("Series Title 001 (2020) (Digital) (Zone-Empire)", "Series Title", 1, 0, 0)]
        [TestCase("Series Title c012.5v2 [Group].cbz", "Series Title", 12.5, 0, 0)]
        [TestCase("Series Title - 012 - 100 Years Later [Group]", "Series Title", 12, 0, 0)]
        [TestCase("Series Title - Volume Title, Chapter 12", "Series Title - Volume Title", 12, 0, 0)]
        [TestCase("Series Title - Volume Title, Chapter 12 [Dametrans][v2]", "Series Title - Volume Title", 12, 0, 0)]
        [TestCase("Series Title - Episode 3 - Chapter Title #02.cbz", "Series Title - Episode 3 - Chapter Title", 2, 0, 0)]
        [TestCase("Название серии Глава 2", "Название серии", 2, 0, 0)]
        [TestCase("Series Title 2019 - Ch. 1.pdf", "Series Title 2019", 1, 0, 0)]
        [TestCase("[BAA]_Series_Title_c7.zip", "Series Title", 7, 0, 0)]
        [TestCase("Series_Title_c106[MT].zip", "Series Title", 106, 0, 0)]
        [TestCase("Series Title c000 (S2 LE BD Omake - SHOP!) [Habanero Scans]", "Series Title", 0, 0, 0)]
        [TestCase("Series Title - Year One 025.5", "Series Title - Year One", 25.5, 0, 0)]
        [TestCase("Series Title - Other Series 006.5 (2019) (Digital) (danke-Empire)", "Series Title - Other Series", 6.5, 0, 0)]
        [TestCase("[PROzess]Series_Title_-_Ch01", "Series Title", 1, 0, 0)]
        [TestCase("Series Title -The Anthology- Chapter Title 2U Chapter 01", "Series Title -The Anthology- Chapter Title 2U", 1, 0, 0)]
        [TestCase("Series Title - Chapter 027 Chapter Title.cbz", "Series Title", 27, 0, 0)]
        [TestCase("Series x Title - Ch.15 - Chapter Title of our 15 Chapter Title.cbz", "Series x Title", 15, 0, 0)]
        [TestCase("Series Title - Chapter 112 Final Chapter (End).cbz", "Series Title", 112, 0, 0)]
        [TestCase("Series Title #001 (March 2016)", "Series Title", 1, 0, 0)]
        [TestCase("Series Title - Chapter 054 Chapter Title (V0).cbz", "Series Title", 54, 0, 0)]
        [TestCase("Series Title, Chapter-Title! - Chapter 038.5 - Volume Announcement.cbz", "Series Title, Chapter-Title!", 38.5, 0, 0)]
        [TestCase("The Series Title - Ch. 177 - The Ball (3).cbz", "The Series Title", 177, 0, 0)]
        [TestCase("Series No. 3 036 (2021) (Digital)", "Series No  3", 36, 0, 0)]
        [TestCase("Series Title's! 001 (Digital) (Anonymous1234)", "Series Title's!", 1, 0, 0)]
        [TestCase("Series x Title - Ch.00 - Let's Start from 0.cbz", "Series x Title", 0, 0, 0)]
        [TestCase("Series Title - Chapter 006 Game 005 - Chapter Title (Part 002).cbz", "Series Title", 6, 0, 0)]
        [TestCase("시리즈 제목 13회#2", "시리즈 제목", 13, 0, 0)]
        [TestCase("Series - Ch 1 - Not Ch but Chaos", "Series", 1, 0, 0)]
        [TestCase("Series Title & the Other Series #0", "Series Title & the Other Series", 0, 0, 0)]
        [TestCase("Series Title 01 - Chapter Title's Life (2004)", "Series Title", 1, 0, 0)]
        [TestCase("Series Title issue #25", "Series Title", 25, 0, 0)]
        [TestCase("Series Title Beyond 02 (of 6) (1999)", "Series Title Beyond", 2, 0, 0)]
        [TestCase("Series Title 033.5 - Chapter-Title 14 (2006) (digital) (Minutemen-Slayer)", "Series Title", 33.5, 0, 0)]
        [TestCase("Series Title Beyond 2.0 001 (2013)", "Series Title Beyond 2 0", 1, 0, 0)]
        [TestCase("Series Title 2077 - Chapter Title #01", "Series Title 2077 - Chapter Title", 1, 0, 0)]
        [TestCase("Series Title 2077 #01", "Series Title 2077", 1, 0, 0)]
        [TestCase("Series Title 012 (Sep 1973) c2c", "Series Title", 12, 0, 0)]
        [TestCase("Series Title 052 (c2c) (2008) (Minutemen-TheCouple)", "Series Title", 52, 0, 0)]
        [TestCase("Series.Title.150.2024.Hybrid.Comic.eBook-BitBook", "Series Title", 150, 0, 0)]
        [TestCase("Series_Title_123.cbz", "Series Title", 123, 0, 0)]
        [TestCase("Series_Title_172_RHS.zip", "Series Title", 172, 0, 0)]
        [TestCase("Series_Title_005__Legacy_465_", "Series Title", 5, 0, 0)]
        [TestCase("Series Title Chp 12", "Series Title", 12, 0, 0)]
        [TestCase("Series Title Chp. 1 (c1fi7)", "Series Title", 1, 0, 0)]
        [TestCase("Series-Title - Ch. 33.5 - Volume 04 Bonus Chapter", "Series-Title", 33.5, 0, 0)]
        [TestCase("Series Title - Ch. 001 - Chapter-Title, Part 1", "Series Title", 1, 0, 0)]
        [TestCase("Series Title v2016 #001 (2016)", "Series Title", 1, 0, 0)]
        [TestCase("Series Title V2000 #57", "Series Title", 57, 0, 0)]
        [TestCase("Series Title v1 038 (1972) (c2c).cbr", "Series Title", 38, 0, 0)]
        [TestCase("Series-Title v1 #201 (September 2007).cbz", "Series-Title", 201, 0, 0)]
        [TestCase("Series Title Vol.2 #1of4 (Release Group 2020)", "Series Title", 1, 0, 0)]
        [TestCase("Series Title Volume 1 Issue 1", "Series Title", 1, 0, 0)]
        [TestCase("Series Title Volume 3, Issue 12", "Series Title", 12, 0, 0)]
        [TestCase("Series Title - V2 - 00", "Series Title", 0, 0, 0)]
        [TestCase("Series Title - V2 - 00 (2020) (digital) (Release Group).cbz", "Series Title", 0, 0, 0)]
        [TestCase("Series Title - V2 - 00 (2020) (Digital).cbz", "Series Title", 0, 0, 0)]
        [TestCase("[Group] Series Title V2 - 00 [A1B2C3D4]", "Series Title V2", 0, 0, 0)]
        [TestCase("[Group] Series Title - V02 - 00 [A1B2C3D4]", "Series Title - V02", 0, 0, 0)]
        [TestCase("Series Title Volume 2020 Issue 5", "Series Title Volume 2020", 5, 0, 0)]
        [TestCase("Series-Title 2099 v1 001 (1992)", "Series-Title 2099", 1, 0, 0)]
        [TestCase("Series Title - Episode 406 (52 Pages).7z", "Series Title", 406, 0, 0)]
        [TestCase("Series Title Other Series - Ep. 014 - Moving In", "Series Title Other Series", 14, 0, 0)]
        [TestCase("Series Title - 4th Chapter Title Ep 02.cbz", "Series Title - 4th Chapter Title", 2, 0, 0)]
        [TestCase("Series Title Vol.TBD Ch.3", "Series Title", 3, 0, 0)]
        [TestCase("Series Title - Digital Colored Comics c162 Chapter Title.cbz", "Series Title", 162, 0, 0)]
        [TestCase("Series Title 3 - 05", "Series Title 3", 5, 0, 0)]
        [TestCase("Series Title - Episode 406 (c2c).cbz", "Series Title", 406, 0, 0)]
        [TestCase("Series_Title_-_Episode_406.cbz", "Series Title", 406, 0, 0)]
        [TestCase("4096 Series Title 0366 [1984-04-28]", "4096 Series Title", 366, 0, 0)]
        [TestCase("Series Title 027 [1939-05-01].cbz", "Series Title", 27, 0, 0)]
        [TestCase("Series Title 024 (09-10 1943)", "Series Title", 24, 0, 0)]
        [TestCase("Series Title Comics 0001 (06-1938)", "Series Title Comics", 1, 0, 0)]
        [TestCase("Series Title Comics 0001 ctc (06-1938)", "Series Title Comics", 1, 0, 0)]
        [TestCase("Series Title 509 36p ctc (12-1981) flattermann.cbr", "Series Title", 509, 0, 0)]
        [TestCase("Series Title 509 ctc (12-1981) flattermann.cbr", "Series Title", 509, 0, 0)]
        [TestCase("Series Title (1 of 3)", "Series Title", 1, 0, 0)]
        [TestCase("Series Title (1 of 12) (1986)", "Series Title", 1, 0, 0)]
        [TestCase("Series Title 01 (of 12) (1986)", "Series Title", 1, 0, 0)]
        [TestCase("Series Title 01 of 12 (1986) (digital).cbr", "Series Title", 1, 0, 0)]
        [TestCase("Series Title 1 of 3", "Series Title", 1, 0, 0)]
        [TestCase("Series_Title_02_of_06_(1999).cbz", "Series Title", 2, 0, 0)]
        [TestCase("漫画 第25话", "漫画", 25, 0, 0)]
        [TestCase("某某漫画 第25话 标题", "某某漫画", 25, 0, 0)]
        [TestCase("漫画第25話", "漫画", 25, 0, 0)]
        [TestCase("시리즈 제목 1화", "시리즈 제목", 1, 0, 0)]
        [TestCase("การ์ตูน ตอนที่ 5", "การ์ตูน", 5, 0, 0)]
        [TestCase("Series Title 153.5b.cbz", "Series Title", 153.5, 0, 0)]
        [TestCase("Series 2b #3", "Series 2b", 3, 0, 0)]
        [TestCase("Series Title 003 (2014) (2 covers) (c2c) (Digi-Hybrid) (SBK-EMPIRE-HD)", "Series Title", 3, 0, 0)]
        [TestCase("The.Series.Title-man.v1.396.c2c.1994.RedRyder", "The Series Title-man v1", 396, 0, 0)]
        [TestCase("Series Title v01 037 (1993, 2012 LT edition) (digital) (Name of Group-Empire)", "Series Title", 37, 0, 0)]
        [TestCase("DC.Comics-Series.Title.No.05.2025.HYBRID.COMIC", "Series Title", 5, 0, 0)]
        [TestCase("Marvel-Series.Title.1998.No.88.2008.HYBRID.COMIC", "Series Title", 88, 0, 0)]
        [TestCase("Image.Comics-The.Series.Title.No.31.2025.HYBRID.COMIC", "The Series Title", 31, 0, 0)]
        [TestCase("The.Series.Title.No.118.2025.SWEDiSH.HYBRiD.COMiC", "The Series Title", 118, 0, 0)]
        [TestCase("Series.Title.Vol.2.No.2.Oct.2008.Comic.eBook-aAF", "Series Title", 2, 0, 0)]
        [TestCase("VIZ.Media.Series.No.3.Chap.050.2021.MANGA.eBook-PNLS", "Series No 3", 50, 0, 0)]
        [TestCase("Series Title v2016 001 (2016)", "Series Title", 1, 0, 0)]
        [TestCase("Series Title Vol.2005 24 (January, 2007)", "Series Title", 24, 0, 0)]
        [TestCase("Series Title v2019 026 november 2022", "Series Title", 26, 0, 0)]
        [TestCase("Series.No.3.c050", "Series No 3", 50, 0, 0)]
        [TestCase("Series No. 3 c050 (2024)", "Series No  3", 50, 0, 0)]
        [TestCase("The Series Title No. 263 Facsimile Edition 001 (2025) (c2c) (digital) (Name-Empire)", "The Series Title No  263 Facsimile Edition", 1, 0, 0)]
        [TestCase("The.Series.Title.No.263.Facsimile.Edition.001.2025.c2c.digital.Name-Empire", "The Series Title No 263 Facsimile Edition", 1, 0, 0)]
        [TestCase("Series-Title No. 138 Facsimile Edition 001 [2025] [c2c] [digital] [Name-Empire]", "Series-Title No  138 Facsimile Edition", 1, 0, 0)]
        [TestCase("Series Title No.947", "Series Title", 947, 0, 0)]
        [TestCase("Series Title No. 947 (2016) (Digital) (Zone-Empire)", "Series Title", 947, 0, 0)]
        [TestCase("Series Title No.947 September 2016", "Series Title", 947, 0, 0)]
        [TestCase("Series Title Vol 4 No 13 Dec 2012 SCAN Comic eBook-iNTENSiTY", "Series Title", 13, 0, 0)]
        [TestCase("Series Title No 1 Feb 2013 SCAN Comic eBook-iNTENSiTY", "Series Title", 1, 0, 0)]
        [TestCase("Series-Title 92 No.10", "Series-Title 92", 10, 0, 0)]
        [TestCase("Series No. 3 C-Annex 001", "Series No  3 C-Annex", 1, 0, 0)]
        [TestCase("Series Title #1½", "Series Title", 1.5, 0, 0)]
        [TestCase("Series-Title 013½ (1992) (Digital)", "Series-Title", 13.5, 0, 0)]
        [TestCase("Series-Title #½ (1998)", "Series-Title", 0.5, 0, 0)]
        [TestCase("Series Title13 #¾ (1994)", "Series Title13", 0.75, 0, 0)]
        [TestCase("Series Title #-1", "Series Title", -1, 0, 0)]
        [TestCase("Series Title Issue -005", "Series Title", -5, 0, 0)]
        [TestCase("Series Title.#-1.(1997).(Digital)", "Series Title", -1, 0, 0)]
        [TestCase("Series.Title.Issue.-005.(1997)", "Series Title", -5, 0, 0)]
        [TestCase("Series Title #-10", "Series Title", 10, 0, 0)]
        [TestCase("Series-51 052.cbz", "Series-51", 52, 0, 0)]
        [TestCase("Series-10 011.cbz", "Series-10", 11, 0, 0)]
        [TestCase("Series Title-89 001.cbz", "Series Title-89", 1, 0, 0)]

        // [TestCase("", "", 0, 0, 0)]
        [TestCase("작품명 제007화", "작품명", 7, 0, 0)]
        [TestCase("[Group] 작품 10.5화", "작품", 10.5, 0, 0)]
        [TestCase("[Group] 作品 10.5話", "作品", 10.5, 0, 0)]
        [TestCase("[Group] 시리즈 제목 01화.v2", "시리즈 제목", 1, 0, 0)]
        [TestCase("[Group] 作品 01話.v2", "作品", 1, 0, 0)]
        [TestCase("[Group] 작품 10.5화.v2", "작품", 10.5, 0, 0)]
        [TestCase("시리즈 제목 01화", "시리즈 제목", 1, 0, 0)]
        [TestCase("시리즈 제목1화", "시리즈 제목", 1, 0, 0)]
        [TestCase("アザーシリーズ 第1話", "アザーシリーズ", 1, 0, 0)]
        [TestCase("시리즈 제목 제1화", "시리즈 제목", 1, 0, 0)]
        [TestCase("시리즈 제목 제 1화", "시리즈 제목", 1, 0, 0)]
        [TestCase("시리즈 제목 제29회", "시리즈 제목", 29, 0, 0)]
        [TestCase("[Group] 시리즈 제목 제029회", "시리즈 제목", 29, 0, 0)]
        [TestCase("시리즈 제목 제 29회", "시리즈 제목", 29, 0, 0)]
        [TestCase("시리즈 제목 - 제10.5화", "시리즈 제목", 10.5, 0, 0)]
        [TestCase("作品 - 第10.5話", "作品", 10.5, 0, 0)]
        [TestCase("시리즈 제목001화", "시리즈 제목", 1, 0, 0)]
        [TestCase("系列标题1话", "系列标题", 1, 0, 0)]
        [TestCase("シリーズ 3話", "シリーズ", 3, 0, 0)]
        [TestCase("[Group] 작품 01화", "작품", 1, 0, 0)]
        [TestCase("[Group] 作品 01話", "作品", 1, 0, 0)]
        [TestCase("시리즈 제목 시즌2-10화", "시리즈 제목 시즌2", 10, 0, 0)]
        [TestCase("[Group] 시리즈 제목 10.5화 [ABCDEF12]", "시리즈 제목", 10.5, 0, 0)]
        [TestCase("シリーズタイトル13-第100話", "シリーズタイトル13", 100, 0, 0)]
        [TestCase("シリーズタイトル 第598話 - 2年後", "シリーズタイトル", 598, 0, 0)]
        [TestCase("[Group] シリーズタイトル 第598話 - 2年後", "シリーズタイトル", 598, 0, 0)]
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
        [TestCase("[Group] 시리즈 제목 10화 [abcdef12]", "abcdef12")]
        [TestCase("[Group] 시리즈 제목 01화-10화 [ABCDEF12]", "ABCDEF12")]
        [TestCase("시리즈 제목 01~10 [ABCDEF12]", "ABCDEF12")]
        [TestCase("Series Title - V02 - 00 (FACBDAEB).cbz", "FACBDAEB")]
        public void should_keep_hash_after_native_chapter(string postTitle, string hash)
        {
            Parser.Parser.ParseTitle(postTitle).ReleaseHash.Should().Be(hash);
        }

        [TestCase("[DeadFish] Another Sequential Show - 01 - Special [Retail][ScanHD]", "Another Sequential Show", 1)]
        [TestCase("[DeadFish] Another Sequential Show - 01 - OVA [Retail][ScanHD]", "Another Sequential Show", 1)]
        [TestCase("[DeadFish] Another Sequential Show - 01 - OVD [Retail][ScanHD]", "Another Sequential Show", 1)]
        [TestCase("[Group] Series Title - V02 - 00 - Special", "Series Title - V02", 0)]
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

        [TestCase("[Underwater] Series Title OVA - Chapter Title -Title- (Retail ScanFHD) [3A561D0E].cbz", "Series Title", 0)]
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
        [TestCase("[HorribleSubs] Series Title!! (01-25) [ScanFHD] (Batch)", "Series Title!!", 1, 25)]
        [TestCase("Series Title (2011) Chapter 99-100 [ScanFHD]", "Series Title (2011)", 99, 100)]
        [TestCase("Series Title 1-13 (English) [ScanHD]", "Series Title", 1, 13)]
        [TestCase("Series.Title.Ch01-12.Complete.English.ScanFHD.Retail", "Series Title", 1, 12)]
        [TestCase("[Judas] Series Title 091-123 [ScanFHD][Multi-Subs]", "Series Title", 91, 123)]
        [TestCase("[Judas] Series Title - 091-123 [ScanFHD][Multi-Subs]", "Series Title", 91, 123)]
        [TestCase("[HorribleSubs] Series Title 01 - 119 [ScanFHD] [Batch]", "Series Title", 1, 119)]
        [TestCase("[Erai-raws] Series Title! - 01~10 [ScanFHD][Multiple Subtitle]", "Series Title!", 1, 10)]
        [TestCase("[Erai-raws] Series-Title! 2 - 01~10 [ScanFHD][Multiple Subtitle]", "Series-Title! 2", 1, 10)]
        [TestCase("[Erai-raws] Series Title! - 01 ~ 10 [ScanFHD][Multiple Subtitle]", "Series Title!", 1, 10)]
        [TestCase("[Erai-raws] Series-Title! 2 - 01 ~ 10 [ScanFHD][Multiple Subtitle]", "Series-Title! 2", 1, 10)]
        [TestCase("Series_Title_2_[01-05]_[AniLibria_TV]_[Digital_ScanFHD]", "Series Title 2", 1, 5)]
        [TestCase("[Moxie] One Series - The Country (892-916) (Retail ScanFHD)", "One Series - The Country", 892, 916)]
        [TestCase("[HatSubs] One Series (1017-1088) (Digital ScanFHD)", "One Series", 1017, 1088)]
        [TestCase("[HatSubs] One Series 1017-1088 (Digital ScanFHD)", "One Series", 1017, 1088)]
        [TestCase("[GroupName] Graphic Novel Issues#10-20 [Retail]", "Graphic Novel", 10, 20)]
        [TestCase("[HorribleSubs] Series Title - #5~15 [ScanFHD]", "Series Title", 5, 15)]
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

        [TestCase("[翻訳組][シリーズタイトル][第1-5話]", "シリーズタイトル", 1, 5)]
        [TestCase("[Fansub][シリーズタイトル][第10~15話]", "シリーズタイトル", 10, 15)]
        [TestCase("[GroupName][シリーズタイトル][第01-05話]", "シリーズタイトル", 1, 5)] // Leading zeros
        [TestCase("シリーズタイトル + 第1-5話", "シリーズタイトル", 1, 5)]
        [TestCase("シリーズタイトル + 第10~20話", "シリーズタイトル", 10, 20)]
        [TestCase("SERIESTITLE_+_第50-55話", "SERIESTITLE", 50, 55)]
        [TestCase("Series Title and the Series Title (01-04) (Ap-Hoshikawa) (2017) [Digital-2100] [Manga FR]", "Series Title and the Series Title", 1, 4)]
        [TestCase("Series Title [Digital] [Chapter 00-139]", "Series Title", 0, 139)]
        [TestCase("[Group] Title V01 - 01-12 [Digital]", "Title V01", 1, 12)]
        [TestCase("[Group] Title V01 - 01-02 [Digital]", "Title V01", 1, 2)]
        [TestCase("Series Title Ch. 5-6 [Group]", "Series Title", 5, 6)]
        [TestCase("Series Title - Chapter 1-7", "Series Title", 1, 7)]
        [TestCase("Series Title Ch. 1–7", "Series Title", 1, 7)]
        [TestCase("Series Title - Ch.120 - 125 [Group]", "Series Title", 120, 125)]
        [TestCase("Series Title Kap. 3-5 [Group]", "Series Title", 3, 5)]
        [TestCase("Series Title Ch. 1000 - 1100 [Group]", "Series Title", 1000, 1100)]
        [TestCase("Series Title #12 - 13 (Digital)", "Series Title", 12, 13)]
        [TestCase("The Series Title #1 - 72 (2006-2012) (Digital) (Group)", "The Series Title", 1, 72)]
        [TestCase("Series Title c060 - 061 (Digital) [Group]", "Series Title", 60, 61)]
        [TestCase("The Series Title #1 - 6 - Chapter Title.cbz", "The Series Title", 1, 6)]
        [TestCase("The Series Title #1-6 - 2003 (Digital)", "The Series Title", 1, 6)]
        [TestCase("Series Title Ch.1000-1002v2 [Group].cbz", "Series Title", 1000, 1002)]
        [TestCase("Series Title Ch.1000 - 1002v2 [Group]", "Series Title", 1000, 1002)]
        [TestCase("Series Title #1 - 5v2 (2016)", "Series Title", 1, 5)]
        [TestCase("Series Title #12–13 (Digital)", "Series Title", 12, 13)]
        [TestCase("Series Title Ch.12 – 13 – Title [Group]", "Series Title", 12, 13)]
        [TestCase("Title - 001 - 050 Complete", "Title", 1, 50)]
        [TestCase("Série Chapitres 1 à 12 (Digital)", "Série", 1, 12)]
        [TestCase("Serie Kapitel 1 bis 12 (Digital)", "Serie", 1, 12)]
        [TestCase("シリーズ 第1-12話 (Digital)", "シリーズ", 1, 12)]

        [TestCase("시리즈 제목 001~100화", "시리즈 제목", 1, 100)]
        [TestCase("作品 001~100話", "作品", 1, 100)]
        [TestCase("作品 001~100话", "作品", 1, 100)]
        [TestCase("作品 第1話～第10話", "作品", 1, 10)]
        [TestCase("作品 第1话～第10话", "作品", 1, 10)]
        [TestCase("시리즈 제목 제1화～제10화", "시리즈 제목", 1, 10)]
        [TestCase("시리즈 제목 Z 번역본 1-112화 [완결] 720px", "시리즈 제목 Z 번역본", 1, 112)]
        [TestCase("Series Season 2 Part 3 10-12화", "Series Season 2 Part 3", 10, 12)]
        [TestCase("Series Chapter 1 - Chapter 100", "Series", 1, 100)]
        [TestCase("Série Chapitre 1 - Chapitre 12", "Série", 1, 12)]
        [TestCase("Serie Kapitel 1 - Kapitel 12", "Serie", 1, 12)]
        [TestCase("Serie Capítulo 1 - Capítulo 12", "Serie", 1, 12)]
        [TestCase("시리즈 제목 1~10", "시리즈 제목", 1, 10)]
        [TestCase("作品 1~10", "作品", 1, 10)]
        [TestCase("作品 1話-10話", "作品", 1, 10)]
        [TestCase("作品 1话 - 10话", "作品", 1, 10)]
        [TestCase("시리즈 제목 1화-10화", "시리즈 제목", 1, 10)]
        [TestCase("시리즈 제목 제1회-제10회", "시리즈 제목", 1, 10)]
        [TestCase("시리즈 제목1화-10화", "시리즈 제목", 1, 10)]
        [TestCase("시리즈 제목 제 1화-10화", "시리즈 제목", 1, 10)]
        [TestCase("다른시리즈1화-10화", "다른시리즈", 1, 10)]
        [TestCase("시리즈 제목 1화-제10화", "시리즈 제목", 1, 10)]
        [TestCase("시리즈 제목 1-제10화", "시리즈 제목", 1, 10)]
        [TestCase("作品 1-第10話", "作品", 1, 10)]
        [TestCase("作品 1話-第10話", "作品", 1, 10)]
        [TestCase("作品 第1話-10話", "作品", 1, 10)]
        [TestCase("作品 第1話 — 10話", "作品", 1, 10)]
        [TestCase("작품 제1화-10화", "작품", 1, 10)]
        [TestCase("[Group] Series Title - V02 - 00 - 05 Complete", "Series Title - V02", 0, 5)]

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

        [TestCase("[Vivid] Series Title V01 [Digital][CBZ][ScanFHD]", "Series Title", 1)]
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

        [TestCase("[Dae-P9] Series Title - 05.5 - V00C01 - Chapter Title (Retail ScanFHD) [5BCD56B8]", "Series Title", 5, 0, 1)]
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

        [TestCase("[Group] Series Title - V02 - 00 (V02C00)", 2, 0)]
        [TestCase("[Group] Series Title - V02 - 00 (V02C01) [Digital]", 2, 1)]
        [TestCase("Series Title - V02 - 00 - Vol02 Ch.01.cbz", 2, 1)]
        [TestCase("Series Title - V02 - 00 - v02.Ch.00 [Digital].cbz", 2, 0)]
        public void should_keep_volume_chapter_after_zero_issue(string postTitle, int volumeNumber, int chapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.VolumeNumbers.Should().Equal(volumeNumber);
            result.ChapterNumbers.Should().Equal(chapterNumber);
        }

        [TestCase("Series Title - V2 - 00 (Special).cbz")]
        [TestCase("Series Title - V02 - 00 (Special) [Digital].cbz")]
        [TestCase("Series Title - V2 - 00 (Holiday Special).cbz")]
        [TestCase("Series Title - V02 - 00 (Specials).cbz")]
        [TestCase("Series Title - V02 - 00 (Especial).cbz")]
        public void should_keep_special_after_zero_issue(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.Special.Should().BeTrue();
        }
    }
}
