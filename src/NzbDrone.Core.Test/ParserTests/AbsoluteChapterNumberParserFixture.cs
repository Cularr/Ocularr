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
        [TestCase("One Piece 1194", "One Piece", 1194, 0, 0)]
        [TestCase("One Piece 1190 (Digital)", "One Piece", 1190, 0, 0)]
        [TestCase("Solo Leveling 179 (2022) (Digital) (LuCaZ)", "Solo Leveling", 179, 0, 0)]
        [TestCase("The Scanlated Series 012", "The Scanlated Series", 12, 0, 0)]

        // [TestCase("", "", 0, 0, 0)]
        public void should_parse_absolute_numbers(string postTitle, string title, decimal absoluteChapterNumber, int volumeNumber, int chapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.AbsoluteChapterNumbers.Single().Should().Be(absoluteChapterNumber);
            result.VolumeNumber.Should().Be(volumeNumber);
            result.ChapterNumbers.SingleOrDefault().Should().Be(chapterNumber);
            result.SeriesTitle.Should().Be(title);
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("[DeadFish] Another Sequential Show - 01 - Special [Retail][ScanHD]", "Another Sequential Show", 1)]
        [TestCase("[DeadFish] Another Sequential Show - 01 - OVA [Retail][ScanHD]", "Another Sequential Show", 1)]
        [TestCase("[DeadFish] Another Sequential Show - 01 - OVD [Retail][ScanHD]", "Another Sequential Show", 1)]
        public void should_parse_absolute_specials(string postTitle, string title, int absoluteChapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.AbsoluteChapterNumbers.Single().Should().Be(absoluteChapterNumber);
            result.VolumeNumber.Should().Be(0);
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
            result.VolumeNumber.Should().Be(0);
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
        [TestCase("[Group] Title V1 05 [Digital]", "Title", 1)]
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
            result.VolumeNumber.Should().Be(volumeNumber);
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
            result.VolumeNumber.Should().Be(0);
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
            result.VolumeNumber.Should().Be(volumeNumber);
            result.ChapterNumbers.First().Should().Be(chapterNumber);
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().NotBeEmpty();
            result.AbsoluteChapterNumbers.First().Should().Be(baseAbsoluteChapter + 0.5m);
            result.Special.Should().BeFalse();
            result.FullVolume.Should().BeFalse();
        }
    }
}
