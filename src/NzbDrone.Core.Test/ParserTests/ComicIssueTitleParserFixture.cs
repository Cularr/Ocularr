using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class ComicIssueTitleParserFixture : CoreTest
    {
        [TestCase("Series-Title 2099 v3 001 2016.cbz", "Series-Title 2099", 1)]
        [TestCase("Series Title 008 V2016 (May, 2016)", "Series Title", 8)]
        [TestCase("5 Series Title 1 V2011 (2011).cbz", "5 Series Title", 1)]
        [TestCase("Series Title Vol 3 002 (2017).cbr", "Series Title", 2)]
        [TestCase("Series Title vol. 2 #2.cbz", "Series Title", 2)]
        [TestCase("Series Title's The Other Series Vol.2012 #01 (of 05) (2012).cbz", "Series Title's The Other Series", 1)]
        [TestCase("Series Title - 2003 - 001.cbz", "Series Title", 1)]
        [TestCase("Series Title, 2008-04-00 (#07) (digital) (.-Novus-HD).cbz", "Series Title", 7)]
        [TestCase("Series-Title, 2021-08-04 (#02) (digital) (Glorith-HD).cbz", "Series-Title", 2)]
        [TestCase("Series Title, 2019-11-20 (02) (digital) (Glorith-HD).cbr", "Series Title", 2)]
        [TestCase("(2018-07) Series No Title 003.cbr", "Series No Title", 3)]
        [TestCase("Series Title 509 36p ctc (12-1981) flattermann.cbr", "Series Title", 509)]
        [TestCase("Series Title 459 {1991-01-05].cbz", "Series Title", 459)]
        [TestCase("SERIES-C 008 (2015) (Digital) (Zone-Empire).cbr", "SERIES-C", 8)]
        public void should_parse_comic_issue(string postTitle, string title, int number)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Concat(result.AbsoluteChapterNumbers).Should().Equal((decimal)number);
            result.IsChronological.Should().BeFalse();
        }

        [TestCase("SERIES-TITLE-23 003 (2011) (Digital) (2063px) (Zone-Empire) [CV244789].cbr", 2011)]
        [TestCase("Series Title 620.1 (2011) (Digital) (2063px) (TheHand-Empire) [CV266640].cbr", 2011)]
        [TestCase("SERIES-C 008 (2015) (Digital) (Zone-Empire).cbr", 2015)]
        [TestCase("Series Title 001 (2020) (Digital) (Zone-Empire)", 2020)]
        [TestCase("Series Title No. 947 (2016) (Digital) (Zone-Empire)", 2016)]
        [TestCase("All Series Title Series Title 001 (2016) (Webrip) (The Last Kryptonian-DCP).cb", 2016)]
        [TestCase("Series Title 40,000- Alternate Title 001 (2018) (Digital) (2014px) (d'argh-Empire) [CV668827].cbr", 2018)]
        public void should_parse_issue_cover_year(string postTitle, int year) => Parser.Parser.ParseTitle(postTitle).CoverYear.Should().Be(year);

        [TestCase("Series-Title 2099 v3 001 2016.cbz")]
        [TestCase("Series Title v01 (2012) (Digital).cbz")]
        public void should_not_parse_cover_year_without_year_after_issue(string postTitle) => Parser.Parser.ParseTitle(postTitle)?.CoverYear.Should().BeNull();

        [TestCase("SERIES-23 003 (2011) (Digital) (2063px) (Zone-Empire) [CV244789].cbr", "SERIES-23", 3)]
        [TestCase("SERIES-23- Chapter Title 001 (2011) (Digital) (2063px) (Kileko-Empire) [CV269289].cbr", "SERIES-23- Chapter Title", 1)]
        [TestCase("Series Title 40,000- Chapter Title 001 (2018) (Digital) (2014px) (d'argh-Empire) [CV668827].cbr", "Series Title 40,000- Chapter Title", 1)]
        [TestCase("[DAN] Series Title 327 002 (1982) (1300px) (data9724-DCP) [CV979769].cbr", "Series Title 327", 2)]
        [TestCase("Series Title- The 1960s-1990s Handbook 001 (2007) (Cover Only) (600px) [CV396594].cbz", "Series Title- The 1960s-1990s Handbook", 1)]
        [TestCase("Series Title 1000000 (1998) (Digital) (1074px) (OkC.O.M.P.U.T.O.-Novus) [CV51256].cbz", "Series Title", 1000000)]
        [TestCase("[FRA] Series Title 1859 (1945) (802px) [CV938321].cbr", "Series Title", 1859)]
        [TestCase("Series Title Four 275 (1985) (1200px) (Bchry-DCP) [CV25260].cbr", "Series Title Four", 275)]
        public void should_parse_western_scan_issue(string postTitle, string title, int number)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Concat(result.AbsoluteChapterNumbers).Should().Equal((decimal)number);
            result.IssueLabel.Should().BeNull();
        }

        [TestCase("Series Title ½ (1998) (Digital) (2 Covers) (1988px) (Name-Empire) [CV165114].cbz", "Series Title", "½")]
        [TestCase("The Series Title 007B (1978) (1024px) [CV269306].cbr", "The Series Title", "007B")]
        [TestCase("Series Title-Other 001A (1997) (Cover Only) (Ivo Brandt Variant) (1280px) (ScanDog) [CV197056].cbr", "Series Title-Other", "001A")]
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
        public void should_keep_decimal_scan_issue_as_chapter_part()
        {
            var result = Parser.Parser.ParseTitle("Series Title 620.1 (2011) (Digital) (2063px) (TheHand-Empire) [CV266640].cbr");

            result.SeriesTitle.Should().Be("Series Title");
            result.AbsoluteChapterNumbers.Should().Equal(620m);
            result.ChapterPartNumber.Should().Be(1);
        }

        [TestCase("Series Title 17 18 (1987) (Webrip) (787px) (LesterFreamon) [CV1030353].cbr", "Series Title")]
        public void should_not_take_unpadded_number_after_numbered_title_as_scan_issue(string postTitle, string title)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
        }

        [TestCase("Series Title 289-290 (2003) (908px) [CV128964].cbr")]
        [TestCase("Series Title V21 999 (2015)")]
        [TestCase("Series Title v01 037 (1993)")]
        public void should_not_take_ranges_or_volume_marked_titles_as_scan_issue(string postTitle)
        {
            Parser.Parser.ComicScanIssueYearRegex().IsMatch(postTitle).Should().BeFalse();
            Parser.Parser.ParseTitle(postTitle).Should().NotBeNull();
        }

        [TestCase("[UTW] Series Title 01 (2002) [ABCDEF12].mkv", "UTW", "ABCDEF12")]
        [TestCase("Series Title 01 (2002) [HorribleSubs].mkv", "HorribleSubs", "")]
        public void should_keep_fansub_group_and_hash_after_year(string postTitle, string group, string hash)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.ReleaseGroup.Should().Be(group);
            result.ReleaseHash.Should().Be(hash);
        }

        [TestCase("Series Title 01 (2002) (ABCDEF12).cbz")]
        [TestCase("Series Title 01 (2002) (Uncut) [ABCDEF12].cbz")]
        public void should_keep_trailing_hash_after_year(string postTitle) => Parser.Parser.ParseTitle(postTitle).ReleaseHash.Should().Be("ABCDEF12");

        [TestCase("Series-Title 2099 v3 001 2016.cbz")]
        [TestCase("Series Title - Other Series 001 (2024)")]
        [TestCase("Series-Title (1986) Volume 01 Issue 001.cbz")]
        [TestCase("Series-Title (1986) #001.cbz")]
        [TestCase("Series-Title 01 (2013).cbz")]
        [TestCase("#1.MU - Series Title-Other (2016) Volume 01.cbz")]
        public void should_not_take_title_hyphen_as_release_group(string postTitle) => Parser.Parser.ParseTitle(postTitle).ReleaseGroup.Should().BeNull();

        [TestCase("Series-Title #001.cbz", "Title")]
        [TestCase("Series-Title (1986) #001-21X1.cbz", "21X1")]
        [TestCase("Series-Title (1986) #001 (Digital) (Rel-Grp).cbz", "Rel-Grp")]
        [TestCase("Series-Title (1986) #001 [Group].cbz", "Group")]
        [TestCase("[Name-Group] Series Title-Other #006AU (2013).cbr", "Name-Group")]
        [TestCase("[Rel-Grp] Series Title-Other (2018) #78.BEY.cbr", "Rel-Grp")]
        public void should_keep_release_group_with_hyphenated_title(string postTitle, string group) => Parser.Parser.ParseTitle(postTitle).ReleaseGroup.Should().Be(group);

        [TestCase("Series Title # 008 V2016.cbz", "Series Title", 8)]
        [TestCase("Series Title V21 999 (2015)", "Series Title V21", 999)]
        [TestCase("Series Title v01 037 (1993)", "Series Title v01", 37)]
        public void should_keep_existing_comic_issue_parse(string postTitle, string title, int number)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Concat(result.AbsoluteChapterNumbers).Should().Equal((decimal)number);
        }

        [Test]
        public void should_keep_volume_followed_by_year_a_volume()
        {
            var result = Parser.Parser.ParseTitle("Marvel Series Title Vol.01 2006 (Digital).cbz");

            result.SeriesTitle.Should().Be("Marvel Series Title");
            result.VolumeNumbers.Should().Equal(1);
            result.FullVolume.Should().BeTrue();
        }

        [TestCase("Series Title #1 – 8 V2016 (2016)")]
        [TestCase("Series Title #001 – 008 V2016")]
        [TestCase("Series Title #001 – 008 (2015)")]
        [TestCase("Series Title #001 ~ 008 (2015)")]
        [TestCase("Series Title Episode 01-08 (2018) 001-008.cbz")]
        public void should_keep_issue_ranges(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be("Series Title");
            result.AbsoluteChapterNumbers.Should().Equal(1, 2, 3, 4, 5, 6, 7, 8);
        }

        [TestCase("Series Title Vol 1 V2016", 1)]
        [TestCase("Series Title Vol 008 V2016", 8)]
        [TestCase("Series Title v01 (1997) 01-08.cbz", 1)]
        [TestCase("Series Title v101 (1997) 1016-1025.cbz", 101)]
        [TestCase("Series Title Vol. 01 (1997) 01-08.cbz", 1)]
        [TestCase("Series Title Vol. 1 (Volume Subtitle) (1997) 01-08.cbz", 1)]
        [TestCase("Series Title Vol. 1 [Volume Subtitle] (1997) 01-08.cbz", 1)]
        [TestCase("Series Title Vol. 1 - Volume Subtitle (1997) 01-08.cbz", 1)]
        [TestCase("Series Title Volume 01 (1997) 01-08.cbz", 1)]
        [TestCase("Series Title Volume 01: Volume Subtitle (1997) 01-08.cbz", 1)]
        [TestCase("Series Title - Tome 01 (1997) 01-08.cbz", 1)]
        [TestCase("Series Title v01-03 (1997) 01-26.cbz", 1, 2, 3)]
        [TestCase("Series Title 17巻 (2024) 144-153.cbz", 17)]
        [TestCase("Series Title 17권 (2024) 144-153.cbz", 17)]
        [TestCase("Series Title 17卷 (2024) 144-153.cbz", 17)]
        [TestCase("Series Title 17册 (2024) 144-153.cbz", 17)]
        [TestCase("Series Title Vol. 1 & 2 (1997) 01-17.cbz", 1, 2)]
        [TestCase("Series Title Vol. 1 + 2 (1997) 01-17.cbz", 1, 2)]
        public void should_keep_marked_volume_before_run_year_a_volume(string postTitle, params int[] volumes)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be("Series Title");
            result.VolumeNumbers.Should().Equal(volumes);
            result.FullVolume.Should().BeTrue();
        }

        [TestCase("Series Title (2026) Volume 1 TPB.cbz", "Series Title (2026)", 2026)]
        [TestCase("Series Title Volume 1 (Digital)", "Series Title", 0)]
        public void should_keep_volume_without_an_issue_number(string postTitle, string title, int year)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be(title);
            result.SeriesTitleInfo.TitleWithoutYear.Should().Be("Series Title");
            result.SeriesTitleInfo.Year.Should().Be(year);
            result.VolumeNumbers.Should().Equal(1);
            result.FullVolume.Should().BeTrue();
        }

        [Test]
        public void should_keep_plural_chapter_marker_out_of_title()
        {
            var result = Parser.Parser.ParseTitle("Series Title Chapters 001 (2015)");

            result.SeriesTitle.Should().Be("Series Title");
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
            var result = Parser.Parser.ParseTitle("Series Title-c 001 (2015)");

            result.SeriesTitle.Should().Be("Series Title");
            result.AbsoluteChapterNumbers.Should().Equal(1);
        }

        [TestCase("Series Title (2026) Volume 1 Issue 7.cbz", "Series Title", 2026, new[] { 7 })]
        [TestCase("Series Title (2026) Volume 1 Issue 7-8.cbz", "Series Title", 2026, new[] { 7, 8 })]
        [TestCase("#1 - Series Title Book 2 - Subtitle (2026) Volume 1.cbr", "Series Title Book 2 - Subtitle", 2026, new[] { 1 })]
        [TestCase("#001 - 006 - Series Title (2012) Volume 01.cbz", "Series Title", 2012, new[] { 1, 2, 3, 4, 5, 6 })]
        [TestCase("Series Title Book 2 - Subtitle (2026) 1-2", "Series Title Book 2 - Subtitle", 2026, new[] { 1, 2 })]
        [TestCase("Series Title (2011) 1 - 2.cbz", "Series Title", 2011, new[] { 1, 2 })]
        [TestCase("Series Title Book 2 - Subtitle (2026) 1-2 (1).cbr", "Series Title Book 2 - Subtitle", 2026, new[] { 1, 2 })]
        [TestCase("Series Title (1981) Volume 01 Issue -01.cbz", "Series Title", 1981, new[] { -1 })]
        [TestCase("#-01 - Series Title (1981) Volume 01.cbz", "Series Title", 1981, new[] { -1 })]
        [TestCase("#013 - Series Title (2024) Volume 01 (1).cbz", "Series Title", 2024, new[] { 13 })]
        [TestCase("Series Title 2099 (1992) Volume 01 Issue 001.cbz", "Series Title 2099", 1992, new[] { 1 })]
        [TestCase("Series Title 2099 - Subtitle (2022) Volume 01 Issue 001.cbz", "Series Title 2099 - Subtitle", 2022, new[] { 1 })]
        [TestCase("Series Title 2099 Subtitle (2023) Volume 01 Issue 001.cbz", "Series Title 2099 Subtitle", 2023, new[] { 1 })]
        [TestCase("Series Title 1602 - Subtitle (2006) Volume 01 Issue 001.cbz", "Series Title 1602 - Subtitle", 2006, new[] { 1 })]
        [TestCase("Series Title 2099 - Subtitle (2022) #001.cbz", "Series Title 2099 - Subtitle", 2022, new[] { 1 })]
        [TestCase("Series Title 2099 Subtitle (2023) #001.cbz", "Series Title 2099 Subtitle", 2023, new[] { 1 })]
        [TestCase("Series Title 1602 - Subtitle (2006) #001.cbz", "Series Title 1602 - Subtitle", 2006, new[] { 1 })]
        public void should_parse_issues_with_parenthesized_run_year(string postTitle, string title, int year, int[] issues)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be($"{title} ({year})");
            result.SeriesTitleInfo.TitleWithoutYear.Should().Be(title);
            result.SeriesTitleInfo.Year.Should().Be(year);
            result.AbsoluteChapterNumbers.Should().Equal(issues.Select(i => (decimal)i));
            result.ChapterNumbers.Should().BeEmpty();
            result.VolumeNumbers.Should().Equal(0);
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("Series Title Vol.2016 #001.cbz", "Series Title", 1, 2016)]
        [TestCase("Series Title 008 V2016 (May, 2016)", "Series Title", 8, 2016)]
        public void should_keep_run_year(string postTitle, string title, int number, int year)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be(title);
            result.SeriesTitleInfo.Year.Should().Be(year);
            result.AbsoluteChapterNumbers.Should().Equal((decimal)number);
        }

        [TestCase("SERIES-C 008 V2016", 8)]
        [TestCase("SERIES-C 459 {1991-01-05]", 459)]
        [TestCase("SERIES-C 509 36p ctc", 509)]
        public void should_keep_uppercase_c_in_title(string postTitle, int number)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be("SERIES-C");
            result.AbsoluteChapterNumbers.Should().Equal((decimal)number);
            result.IsChronological.Should().BeFalse();
        }

        [TestCase("Series x Title Band 013 (2024)", "Series x Title", new[] { 13 }, new int[0])]
        [TestCase("Series Title Tomo 072 (2015)", "Series Title", new[] { 72 }, new int[0])]
        [TestCase("Series Title Vol.01 04 V2016", "Series Title", new[] { 0 }, new[] { 4 })]
        [TestCase("Series Title Vol 1 04 V2016", "Series Title", new[] { 0 }, new[] { 4 })]
        [TestCase("Series Title Volume 1 04 125p (2015)", "Series Title", new[] { 0 }, new[] { 4 })]
        [TestCase("Series Title Bd 3 04 [2015-01-01]", "Series Title", new[] { 3, 4 }, new int[0])]
        [TestCase("Series Title Kapitel 012 (2015)", "Series Title", new[] { 0 }, new[] { 12 })]
        [TestCase("Series Title V01 #04 V2016", "Series Title", new[] { 0 }, new[] { 4 })]
        [TestCase("Series Title Ch 01 04 125p (2015)", "Series Title", new[] { 0 }, new[] { 1 })]
        [TestCase("Series Title Vol 1 1004 (2015)", "Series Title", new[] { 1 }, new int[0])]
        [TestCase("Series Title Chapitres 008 (2015)", "Series Title", new[] { 0 }, new[] { 8 })]
        [TestCase("Series Title Episode 008 (2015)", "Series Title", new[] { 0 }, new[] { 8 })]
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

        [TestCase("Series Title Vol01Ch01-08 (1997) 01-08.cbz", "Series Title", "1", "1,2,3,4,5,6,7,8", "")]
        [TestCase("Series Title Ch01-08 (1997) 01-08.cbz", "Series Title", "0", "", "1,2,3,4,5,6,7,8")]
        [TestCase("Series Title V1, 2 V2016", "Series Title", "1,2", "", "")]
        [TestCase("Series Title V1, 2 125p (2015)", "Series Title", "1,2", "", "")]
        [TestCase("Series Title V01, 04 V2016", "Series Title", "1,4", "", "")]
        [TestCase("Series Title V01 + 04 V2016", "Series Title", "1,4", "", "")]
        [TestCase("Series Title Vols 1 04 V2016", "Series Title", "1,2,3,4", "", "")]
        [TestCase("Series Title Vol  1 04 V2016", "Series Title", "1,2,3,4", "", "")]
        [TestCase("Series Title Chapters 001 bis 008 (2015)", "Series Title", "0", "", "1,2,3,4,5,6,7,8")]
        [TestCase("Series Title Chapters 001 à 008 (2015)", "Series Title", "0", "", "1,2,3,4,5,6,7,8")]
        [TestCase("Название серии Том 10 Глава 025 (2015)", "Название серии", "10", "25", "")]
        [TestCase("Series Title vol 1 (Hardcover) - 2003 - 001", "Series Title", "1", "", "")]
        [TestCase("Series Title Vol 1 Ch 2, 2008-04-00 (#07)", "Series Title", "1", "2", "")]
        [TestCase("Series Title 章 008 (2015)", "Series Title", "0", "", "8")]
        [TestCase("Series Title i 008 (2015)", "Series Title", "0", "", "8")]
        [TestCase("Series Title C 008 (2015)", "Series Title", "0", "", "8")]
        [TestCase("Series Title C001 008 (2015)", "Series Title", "0", "", "1")]
        [TestCase("Series Title I 008 (2015)", "Series Title", "0", "", "8")]
        [TestCase("Series Title-I 008 (2015)", "Series Title", "0", "", "8")]
        [TestCase("Series Title-i 008 (2015)", "Series Title", "0", "", "8")]
        [TestCase("Series Title-C01 008 (2015)", "Series Title", "0", "", "1")]
        [TestCase("Series Title Books 1 04 V2016", "Series Title", "1,2,3,4", "", "")]
        [TestCase("Series Title Bände 1 04 V2016", "Series Title", "1,2,3,4", "", "")]
        [TestCase("Название серии Тома 072 (2015)", "Название серии", "72", "", "")]
        [TestCase("Series Title Тома 1 04 V2016", "Series Title", "1,2,3,4", "", "")]
        [TestCase("Series Title Part 2 004 (2015)", "Series Title", "1", "2", "")]
        [TestCase("Series Title 1x05 004 (2015)", "Series Title", "1", "5", "")]
        [TestCase("Series Title Vol..1 04 V2016", "Series Title", "0", "", "4")]
        [TestCase("Series Title Vol .1 04 V2016", "Series Title", "0", "", "4")]
        public void should_not_rewrite_numbers_in_numbered_releases(string postTitle, string title, string volumes, string chapters, string absolute)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be(title);
            string.Join(",", result.VolumeNumbers).Should().Be(volumes);
            string.Join(",", result.ChapterNumbers).Should().Be(chapters);
            string.Join(",", result.AbsoluteChapterNumbers).Should().Be(absolute);
        }

        [TestCase("The Series Title v1 02 (of 3) (1994) (The Willow Company) (Tonyz).cbr", "The Series Title", 2)]
        [TestCase("Series Title 2 (of 2) (1969).rar", "Series Title", 2)]
        [TestCase("Series Title 2259 #008 - Simple Truth 03 (of 06) (2021) (digital) (Name of Group-Empire).cbr", "Series Title 2259", 8)]
        [TestCase("Series Title 2259 008 - Simple Truth 03 (of 06) (2021) (digital) (Name of Group-Empire).cbr", "Series Title 2259", 8)]
        [TestCase("Series Title Presents- Free Comic Book Day 2007 (2007) (Digital) (1081px) (Helga Phugly) [CV133658].cbr", "Series Title Presents- Free Comic Book Day", 2007)]
        [TestCase("Series Title v1 3 (1957) -- Chapter Title (noads).cbz", "Series Title", 3)]
        [TestCase("[Group] Title V1 05 [Digital]", "Title", 5)]
        [TestCase("Series-Title-V1-067.cbr", "Series-Title", 67)]
        [TestCase("Series Title - Chapter Title - DIAMOND-88 1 (2021) (Digital) (Kileko-Empire).cbz", "Series Title - Chapter Title - DIAMOND-88", 1)]
        [TestCase("Series Title 2077 - Chapter Title 02 (2021) (digital) (Name of Group-Empire).cbr", "Series Title 2077 - Chapter Title", 2)]
        [TestCase("SERIES-23 Legacy 003.cbz", "SERIES-23 Legacy", 3)]
        [TestCase("SERIES-23 - Chapter Title 001.cbz", "SERIES-23 - Chapter Title", 1)]
        [TestCase("Series Title Book 3 #7 (2020)", "Series Title Book 3", 7)]
        public void should_parse_rare_comic_issue_forms(string postTitle, string title, int number)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.FullVolume.Should().BeFalse();
            result.VolumeNumbers.Should().Equal(0);
            result.AbsoluteChapterNumbers.Should().Equal((decimal)number);
        }

        [TestCase("Series Title '89 (2021) (Webrip) (The Last Kryptonian-DCP).cbr")]
        [TestCase("Series Title - Chapter Title - DIAMOND-88 (2021) (Digital) (Kileko-Empire).cbz")]
        [TestCase("Series Title vol 4 125p (2015)")]
        public void should_not_take_title_numbers_as_issue(string postTitle) => Parser.Parser.ParseTitle(postTitle).Should().BeNull();

        [TestCase("Series Title v01-03 (2003).cbz", "Series Title", "1,2,3")]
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
