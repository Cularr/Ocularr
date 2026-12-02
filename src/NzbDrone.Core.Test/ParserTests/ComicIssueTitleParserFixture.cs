using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class ComicIssueTitleParserFixture : CoreTest
    {
        [TestCase("Spider-Man 2099 v3 001 2016.cbz", "Spider-Man 2099", 1)]
        [TestCase("Deadpool 008 V2016 (May, 2016)", "Deadpool", 8)]
        [TestCase("5 Ronin 1 V2011 (2011).cbz", "5 Ronin", 1)]
        [TestCase("Grimm Tales Of Terror Vol 3 002 (2017).cbr", "Grimm Tales Of Terror", 2)]
        [TestCase("Monster Island vol. 2 #2.cbz", "Monster Island", 2)]
        [TestCase("Michael Avon Oeming's The Victories Vol.2012 #01 (of 05) (2012).cbz", "Michael Avon Oeming's The Victories", 1)]
        [TestCase("Tokyo Storm Warning - 2003 - 001.cbz", "Tokyo Storm Warning", 1)]
        [TestCase("Gotham Underground, 2008-04-00 (#07) (digital) (.-Novus-HD).cbz", "Gotham Underground", 7)]
        [TestCase("X-Men, 2021-08-04 (#02) (digital) (Glorith-HD).cbz", "X-Men", 2)]
        [TestCase("Excalibur, 2019-11-20 (02) (digital) (Glorith-HD).cbr", "Excalibur", 2)]
        [TestCase("(2018-07) Justice League No Justice 003.cbr", "Justice League No Justice", 3)]
        [TestCase("Detective Comics 509 36p ctc (12-1981) flattermann.cbr", "Detective Comics", 509)]
        [TestCase("Eagle 459 {1991-01-05].cbz", "Eagle", 459)]
        [TestCase("ODY-C 008 (2015) (Digital) (Zone-Empire).cbr", "ODY-C", 8)]
        public void should_parse_comic_issue(string postTitle, string title, int number)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Concat(result.AbsoluteChapterNumbers).Should().Equal((decimal)number);
            result.IsChronological.Should().BeFalse();
        }

        [TestCase("X-23 003 (2011) (Digital) (2063px) (Zone-Empire) [CV244789].cbr", 2011)]
        [TestCase("Thor 620.1 (2011) (Digital) (2063px) (TheHand-Empire) [CV266640].cbr", 2011)]
        [TestCase("ODY-C 008 (2015) (Digital) (Zone-Empire).cbr", 2015)]
        [TestCase("Red Cap 001 (2020) (Digital) (Zone-Empire)", 2020)]
        [TestCase("Detective Comics No. 947 (2016) (Digital) (Zone-Empire)", 2016)]
        [TestCase("All Star Batman 001 (2016) (Webrip) (The Last Kryptonian-DCP).cb", 2016)]
        [TestCase("Warhammer 40,000- Fallen 001 (2018) (Digital) (2014px) (d'argh-Empire) [CV668827].cbr", 2018)]
        public void should_parse_issue_cover_year(string postTitle, int year)
        {
            Parser.Parser.ParseTitle(postTitle).CoverYear.Should().Be(year);
        }

        [TestCase("Spider-Man 2099 v3 001 2016.cbz")]
        [TestCase("Saga v01 (2012) (Digital).cbz")]
        public void should_not_parse_cover_year_without_year_after_issue(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle)?.CoverYear.Should().BeNull();
        }

        [TestCase("X-23 003 (2011) (Digital) (2063px) (Zone-Empire) [CV244789].cbr", "X-23", 3)]
        [TestCase("X-23- The Killing Dream 001 (2011) (Digital) (2063px) (Kileko-Empire) [CV269289].cbr", "X-23- The Killing Dream", 1)]
        [TestCase("Warhammer 40,000- Fallen 001 (2018) (Digital) (2014px) (d'argh-Empire) [CV668827].cbr", "Warhammer 40,000- Fallen", 1)]
        [TestCase("[DAN] Agent 327 002 (1982) (1300px) (data9724-DCP) [CV979769].cbr", "Agent 327", 2)]
        [TestCase("Marvel Legacy- The 1960s-1990s Handbook 001 (2007) (Cover Only) (600px) [CV396594].cbz", "Marvel Legacy- The 1960s-1990s Handbook", 1)]
        [TestCase("Green Arrow 1000000 (1998) (Digital) (1074px) (OkC.O.M.P.U.T.O.-Novus) [CV51256].cbz", "Green Arrow", 1000000)]
        [TestCase("[FRA] Pif Gadget 1859 (1945) (802px) [CV938321].cbr", "Pif Gadget", 1859)]
        [TestCase("Fantastic Four 275 (1985) (1200px) (Bchry-DCP) [CV25260].cbr", "Fantastic Four", 275)]
        public void should_parse_western_scan_issue(string postTitle, string title, int number)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Concat(result.AbsoluteChapterNumbers).Should().Equal((decimal)number);
            result.IssueLabel.Should().BeNull();
        }

        [TestCase("Generation X ½ (1998) (Digital) (2 Covers) (1988px) (Marika-Empire) [CV165114].cbz", "Generation X", "½")]
        [TestCase("The Marvel Comics Index 007B (1978) (1024px) [CV269306].cbr", "The Marvel Comics Index", "007B")]
        [TestCase("Spider-Man-Badrock 001A (1997) (Cover Only) (Marat Mychaels Variant) (1280px) (ScanDog) [CV197056].cbr", "Spider-Man-Badrock", "001A")]
        public void should_parse_western_scan_issue_label(string postTitle, string title, string label)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.IssueLabel.Should().Be(label);
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
        }

        [Test]
        public void should_keep_decimal_scan_issue_as_split_part()
        {
            var result = Parser.Parser.ParseTitle("Thor 620.1 (2011) (Digital) (2063px) (TheHand-Empire) [CV266640].cbr");

            result.SeriesTitle.Should().Be("Thor");
            result.AbsoluteChapterNumbers.Should().Equal(620m);
            result.SplitPartNumber.Should().Be(1);
        }

        [TestCase("Arken Sword 17 18 (1987) (Webrip) (787px) (LesterFreamon) [CV1030353].cbr", "Arken Sword")]
        public void should_not_take_unpadded_number_after_numbered_title_as_scan_issue(string postTitle, string title)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
        }

        [TestCase("Cerebus 289-290 (2003) (908px) [CV128964].cbr")]
        [TestCase("Sequential Title V21 999 (2015)")]
        [TestCase("Usagi Yojimbo v01 037 (1993)")]
        public void should_not_take_ranges_or_volume_marked_titles_as_scan_issue(string postTitle)
        {
            Parser.Parser.ComicScanIssueYearRegex().IsMatch(postTitle).Should().BeFalse();
            Parser.Parser.ParseTitle(postTitle).Should().NotBeNull();
        }

        [TestCase("[UTW] Naruto 01 (2002) [ABCDEF12].mkv", "UTW", "ABCDEF12")]
        [TestCase("Naruto 01 (2002) [HorribleSubs].mkv", "HorribleSubs", "")]
        public void should_keep_fansub_group_and_hash_after_year(string postTitle, string group, string hash)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.ReleaseGroup.Should().Be(group);
            result.ReleaseHash.Should().Be(hash);
        }

        [TestCase("Naruto 01 (2002) (ABCDEF12).cbz")]
        [TestCase("Naruto 01 (2002) (Uncut) [ABCDEF12].cbz")]
        public void should_keep_trailing_hash_after_year(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle).ReleaseHash.Should().Be("ABCDEF12");
        }

        [TestCase("Spider-Man 2099 v3 001 2016.cbz")]
        [TestCase("X-Men - Days of Future Past 001 (2024)")]
        public void should_not_take_title_hyphen_as_release_group(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle).ReleaseGroup.Should().BeNull();
        }

        [TestCase("Batman # 008 V2016.cbz", "Batman", 8)]
        [TestCase("Sequential Title V21 999 (2015)", "Sequential Title V21", 999)]
        [TestCase("Usagi Yojimbo v01 037 (1993)", "Usagi Yojimbo v01", 37)]
        public void should_keep_existing_comic_issue_parse(string postTitle, string title, int number)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Concat(result.AbsoluteChapterNumbers).Should().Equal((decimal)number);
        }

        [Test]
        public void should_keep_volume_followed_by_year_a_volume()
        {
            var result = Parser.Parser.ParseTitle("Marvel Zombies Vol.01 2006 (Digital).cbz");

            result.SeriesTitle.Should().Be("Marvel Zombies");
            result.VolumeNumbers.Should().Equal(1);
            result.FullVolume.Should().BeTrue();
        }

        [TestCase("Batman #1 – 8 V2016 (2016)")]
        [TestCase("Batman #001 – 008 V2016")]
        [TestCase("Batman #001 – 008 (2015)")]
        [TestCase("Batman #001 ~ 008 (2015)")]
        public void should_keep_issue_ranges(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be("Batman");
            result.AbsoluteChapterNumbers.Should().Equal(1, 2, 3, 4, 5, 6, 7, 8);
        }

        [TestCase("Batman Vol 1 V2016", 1)]
        [TestCase("Batman Vol 008 V2016", 8)]
        public void should_keep_marked_volume_before_run_year_a_volume(string postTitle, int volume)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be("Batman");
            result.VolumeNumbers.Should().Equal(volume);
            result.FullVolume.Should().BeTrue();
        }

        [Test]
        public void should_keep_plural_chapter_marker_out_of_title()
        {
            var result = Parser.Parser.ParseTitle("Batman Chapters 001 (2015)");

            result.SeriesTitle.Should().Be("Batman");
            result.AbsoluteChapterNumbers.Should().Equal(1);
        }

        [TestCase("Series Title V01 04 125p (2015)")]
        [TestCase("Series Title V01 04 [2015-01-01]")]
        [TestCase("Series Title V01 04 V2016")]
        [TestCase("Series Title V01 04 V2016 (2016)")]
        [TestCase("Series Title V01 04 (ScanFHD Retail)")]
        public void should_parse_spaced_number_after_volume_as_issue(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be("Series Title");
            result.AbsoluteChapterNumbers.Should().Equal(4);
            result.FullVolume.Should().BeFalse();
        }

        [Test]
        public void should_keep_hyphenated_chapter_marker_out_of_title()
        {
            var result = Parser.Parser.ParseTitle("Batman-c 001 (2015)");

            result.SeriesTitle.Should().Be("Batman");
            result.AbsoluteChapterNumbers.Should().Equal(1);
        }

        [TestCase("Batman Vol.2016 #001.cbz", "Batman", 1, 2016)]
        [TestCase("Deadpool 008 V2016 (May, 2016)", "Deadpool", 8, 2016)]
        public void should_keep_run_year(string postTitle, string title, int number, int year)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be(title);
            result.SeriesTitleInfo.Year.Should().Be(year);
            result.AbsoluteChapterNumbers.Should().Equal((decimal)number);
        }

        [TestCase("ODY-C 008 V2016", 8)]
        [TestCase("ODY-C 459 {1991-01-05]", 459)]
        [TestCase("ODY-C 509 36p ctc", 509)]
        public void should_keep_uppercase_c_in_title(string postTitle, int number)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be("ODY-C");
            result.AbsoluteChapterNumbers.Should().Equal((decimal)number);
            result.IsChronological.Should().BeFalse();
        }

        [TestCase("Spy x Family Band 013 (2024)", "Spy x Family", new[] { 13 }, new int[0])]
        [TestCase("Naruto Tomo 072 (2015)", "Naruto", new[] { 72 }, new int[0])]
        [TestCase("Series Title Vol.01 04 V2016", "Series Title", new[] { 0 }, new[] { 4 })]
        [TestCase("Series Title Vol 1 04 V2016", "Series Title", new[] { 0 }, new[] { 4 })]
        [TestCase("Series Title Volume 1 04 125p (2015)", "Series Title", new[] { 0 }, new[] { 4 })]
        [TestCase("Series Title Bd 3 04 [2015-01-01]", "Series Title", new[] { 3, 4 }, new int[0])]
        [TestCase("Series Title Kapitel 012 (2015)", "Series Title", new[] { 0 }, new[] { 12 })]
        [TestCase("Series Title V01 #04 V2016", "Series Title", new[] { 0 }, new[] { 4 })]
        [TestCase("Series Title Ch 01 04 125p (2015)", "Series Title", new[] { 0 }, new[] { 1 })]
        [TestCase("Series Title Vol 1 1004 (2015)", "Series Title", new[] { 1 }, new int[0])]
        [TestCase("Batman Chapitres 008 (2015)", "Batman", new[] { 0 }, new[] { 8 })]
        [TestCase("Batman Episode 008 (2015)", "Batman", new[] { 0 }, new[] { 8 })]
        [TestCase("Series Title Vol_1 04 V2016", "Series Title", new[] { 0 }, new[] { 4 })]
        [TestCase("Series Title Ch_01 04 125p (2015)", "Series Title", new[] { 0 }, new[] { 1 })]
        [TestCase("Series Title Capitulo 012 (2015)", "Series Title", new[] { 0 }, new[] { 12 })]
        public void should_not_rewrite_numbers_after_volume_or_chapter_markers(string postTitle, string title, int[] volumes, int[] absolute)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be(title);
            result.VolumeNumbers.Should().Equal(volumes);
            result.AbsoluteChapterNumbers.Should().Equal(absolute.Select(a => (decimal)a));
        }

        [TestCase("Batman V1, 2 V2016", "Batman", "1,2", "", "")]
        [TestCase("Batman V1, 2 125p (2015)", "Batman", "1,2", "", "")]
        [TestCase("Series Title V01, 04 V2016", "Series Title", "1,4", "", "")]
        [TestCase("Series Title V01 + 04 V2016", "Series Title", "1,4", "", "")]
        [TestCase("Series Title Vols 1 04 V2016", "Series Title", "1,2,3,4", "", "")]
        [TestCase("Series Title Vol  1 04 V2016", "Series Title", "1,2,3,4", "", "")]
        [TestCase("Batman Chapters 001 bis 008 (2015)", "Batman", "0", "", "1,2,3,4,5,6,7,8")]
        [TestCase("Batman Chapters 001 à 008 (2015)", "Batman", "0", "", "1,2,3,4,5,6,7,8")]
        [TestCase("Ван Пис Том 10 Глава 025 (2015)", "Ван Пис", "10", "25", "")]
        [TestCase("Batman vol 1 (Hardcover) - 2003 - 001", "Batman", "1", "", "")]
        [TestCase("Batman Vol 1 Ch 2, 2008-04-00 (#07)", "Batman", "1", "2", "")]
        [TestCase("Batman 章 008 (2015)", "Batman", "0", "", "8")]
        [TestCase("Batman i 008 (2015)", "Batman", "0", "", "8")]
        [TestCase("Batman C 008 (2015)", "Batman", "0", "", "8")]
        [TestCase("Batman C001 008 (2015)", "Batman", "0", "", "1")]
        [TestCase("Batman I 008 (2015)", "Batman", "0", "", "8")]
        [TestCase("Batman-I 008 (2015)", "Batman", "0", "", "8")]
        [TestCase("Batman-i 008 (2015)", "Batman", "0", "", "8")]
        [TestCase("Batman-C01 008 (2015)", "Batman", "0", "", "1")]
        [TestCase("Series Title Books 1 04 V2016", "Series Title", "1,2,3,4", "", "")]
        [TestCase("Batman Bände 1 04 V2016", "Batman", "1,2,3,4", "", "")]
        [TestCase("Наруто Тома 072 (2015)", "Наруто", "72", "", "")]
        [TestCase("Series Title Тома 1 04 V2016", "Series Title", "1,2,3,4", "", "")]
        [TestCase("Series Title Part 2 004 (2015)", "Series Title", "1", "2", "")]
        [TestCase("Series Title 1x05 004 (2015)", "Series Title", "1", "5", "")]
        [TestCase("Series Title Vol..1 04 V2016", "Series Title", "0", "", "4")]
        [TestCase("Batman Vol .1 04 V2016", "Batman", "0", "", "4")]
        public void should_not_rewrite_numbers_in_numbered_releases(string postTitle, string title, string volumes, string chapters, string absolute)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be(title);
            string.Join(",", result.VolumeNumbers).Should().Be(volumes);
            string.Join(",", result.ChapterNumbers).Should().Be(chapters);
            string.Join(",", result.AbsoluteChapterNumbers).Should().Be(absolute);
        }

        [TestCase("The Golden Adventures of Brett Hull v1 02 (of 3) (1994) (The Patrick Company) (Tonyz).cbr", "The Golden Adventures of Brett Hull", 2)]
        [TestCase("Crazy Weird Comics 2 (of 2) (1969).rar", "Crazy Weird Comics", 2)]
        [TestCase("Elephantmen 2259 #008 - Simple Truth 03 (of 06) (2021) (digital) (Son of Ultron-Empire).cbr", "Elephantmen 2259", 8)]
        [TestCase("Elephantmen 2259 008 - Simple Truth 03 (of 06) (2021) (digital) (Son of Ultron-Empire).cbr", "Elephantmen 2259", 8)]
        [TestCase("Arcana Studio Presents- Free Comic Book Day 2007 (2007) (Digital) (1081px) (Helga Phugly) [CV133658].cbr", "Arcana Studio Presents- Free Comic Book Day", 2007)]
        [TestCase("Monster Island v1 3 (1957) -- The Revenge Of King Klong (noads).cbz", "Monster Island", 3)]
        [TestCase("[Group] Title V1 05 [Digital]", "Title", 5)]
        [TestCase("X-Men-V1-067.cbr", "X-Men", 67)]
        [TestCase("Star Wars - War of the Bounty Hunters - IG-88 1 (2021) (Digital) (Kileko-Empire).cbz", "Star Wars - War of the Bounty Hunters - IG-88", 1)]
        [TestCase("Cyberpunk 2077 - You Have My Word 02 (2021) (digital) (Son of Ultron-Empire).cbr", "Cyberpunk 2077 - You Have My Word", 2)]
        [TestCase("X-23 Legacy 003.cbz", "X-23 Legacy", 3)]
        [TestCase("X-23 - Deadly Regenesis 001.cbz", "X-23 - Deadly Regenesis", 1)]
        public void should_parse_rare_comic_issue_forms(string postTitle, string title, int number)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.FullVolume.Should().BeFalse();
            result.VolumeNumbers.Should().Equal(0);
            result.AbsoluteChapterNumbers.Should().Equal((decimal)number);
        }

        [TestCase("Batman '89 (2021) (Webrip) (The Last Kryptonian-DCP).cbr")]
        [TestCase("Star Wars - War of the Bounty Hunters - IG-88 (2021) (Digital) (Kileko-Empire).cbz")]
        [TestCase("Series Title vol 4 125p (2015)")]
        public void should_not_take_title_numbers_as_issue(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle).Should().BeNull();
        }

        [TestCase("Naruto v01-03 (2003).cbz", "Naruto", "1,2,3")]
        [TestCase("Series Title v1-5.cbz", "Series Title", "1,2,3,4,5")]
        public void should_keep_volume_ranges_a_pack(string postTitle, string title, string volumes)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be(title);
            string.Join(",", result.VolumeNumbers).Should().Be(volumes);
            result.FullVolume.Should().BeTrue();
        }
    }
}
