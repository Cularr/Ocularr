using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class MagazineIssueParserFixture : CoreTest
    {
        [TestCase("(一般コミック・雑誌) シリーズタイトル 2017年9月号 (comic) monthly series title magazine 2017-9", "シリーズタイトル", "9/2017")]
        [TestCase("ヤングシリーズタイトル 2014年17月号 Complete (Series Title 2014-17)", "ヤングシリーズタイトル", "17/2014")]
        [TestCase("ヤングシリーズタイトル 2014年17月号 [Series Title 2014-17]", "ヤングシリーズタイトル", "17/2014")]
        [TestCase("Series Title 2014-17 [ヤングシリーズタイトル 2014年17月号 Complete]", "Series Title", "17/2014")]
        [TestCase("Series Title 2011.15", "Series Title", "15/2011")]
        [TestCase("Series Title Magazine (1977) 1981-03.cbz", "Series Title Magazine (1977)", "3/1981")]
        [TestCase("Weekly Series Title Magazine (1970) 2018-9.cbz", "Weekly Series Title Magazine (1970)", "9/2018")]
        [TestCase("Weekly Series Title Magazine (1970) 2018-32.cbz", "Weekly Series Title Magazine (1970)", "32/2018")]
        [TestCase("Series Title Magazine - 2013.02 - Honky Tonk Heroes - The Music That In", "Series Title Magazine", "2/2013")]
        [TestCase("シリーズタイトル 2019年24号 [Weekly Series Title Magazine 2019-24]", "シリーズタイトル", "24/2019")]
        [TestCase("シリーズタイトル 2019年36-37号 [Weekly Series Title Magazine 2019-36-37]", "シリーズタイトル", "36-37/2019")]
        [TestCase("シリーズタイトル 2022年02-03号 [Weekly Series Title Magazine 2022-02-03] [comics888]", "シリーズタイトル", "2-3/2022")]
        [TestCase("シリーズタイトル 2018年32号 [Weekly Series Title Magazine 2018-32]", "シリーズタイトル", "32/2018")]
        [TestCase("シリーズタイトル 2018年36・37合併号 [Weekly Series Title Magazine 2018-36-37]", "シリーズタイトル", "36-37/2018")]
        [TestCase("週刊シリーズタイトル2019年17号 [Weekly Series Title Magazine 2019-17]", "週刊シリーズタイトル", "17/2019")]
        [TestCase("週刊シリーズタイトル2019年3０号 [Weekly Series Title Magazine 2019-3０]", "週刊シリーズタイトル", "30/2019")]
        [TestCase("シリーズタイトル ２０２４年３月号.zip", "シリーズタイトル", "3/2024")]
        [TestCase("[雑誌] 月刊シリーズタイトル 2017年03月号 [Monthly Series Title Magazine 2017-03]", "月刊シリーズタイトル", "3/2017")]
        [TestCase("[雑誌] ヤングシリーズタイトル 2017年16号 [Series Title 2017-16]", "ヤングシリーズタイトル", "16/2017")]
        [TestCase("[Afang Raw] デジタル版シリーズタイトル 2020年6月号 (Monthly Series Title Magazine 06-2020)", "シリーズタイトル", "6/2020")]
        [TestCase("ヤングシリーズタイトル 2020年 No.08 [Series Title 2020-08]", "ヤングシリーズタイトル", "8/2020")]
        [TestCase("Series Title Magazine 系列标题 2019年12月", "Series Title Magazine 系列标题", "12/2019")]
        [TestCase("シリーズタイトル 2020年10月 [Monthly Series Title Magazine 2020 #10]", "シリーズタイトル", "10/2020")]
        [TestCase("シリーズタイトル 2014年12月 Monthly Series Title Magazine 2014-12 ebook digital rip 1600px PNG", "シリーズタイトル", "12/2014")]
        [TestCase("Weekly Series Title 2024 51週刊シリーズタイトル 2024年51号", "Weekly Series Title", "51/2024")]
        [TestCase("Weekly Series Title 2024  22・23週刊シリーズタイトル 2024年22・23号", "Weekly Series Title", "22-23/2024")]
        [TestCase("Weekly Series Title 2024 Issue 21 週刊シリーズタイトル 2024年21号", "Weekly Series Title", "21/2024")]
        [TestCase("Weekly Series Title Issue 01 週刊シリーズタイトル 2024年01号", "Weekly Series Title", "1/2024")]
        [TestCase("月刊シリーズタイトル 2020 Vol.05 [Monthly SERIES TITLE Magazine 2020-05]", "月刊シリーズタイトル", "5/2020")]
        [TestCase("月刊シリーズタイトル 2020 Vol.09 [Monthly SERIES TITLE Magazine 2020-09]", "月刊シリーズタイトル", "9/2020")]
        [TestCase("Weekly Series Title Magazine 2024 W32 ScanFHD Digital", "Weekly Series Title Magazine", "32/2024")]
        [TestCase("Weekly Series Title Magazine 2024 week 32 ScanFHD Digital", "Weekly Series Title Magazine", "32/2024")]
        [TestCase("Weekly Series Title Magazine 2024 Woche 10 ScanFHD Digital", "Weekly Series Title Magazine", "10/2024")]
        [TestCase("Weekly Series Title Magazine 1990 22주 ScanFHD Digital", "Weekly Series Title Magazine", "22/1990")]
        [TestCase("Weekly Series Title Magazine 2024 32周 ScanFHD Digital", "Weekly Series Title Magazine", "32/2024")]
        [TestCase("Weekly Series Title Magazine 2024 32 неделя ScanFHD Digital", "Weekly Series Title Magazine", "32/2024")]
        [TestCase("Weekly Series Title Magazine 2024 32# ScanFHD Digital", "Weekly Series Title Magazine", "32/2024")]
        [TestCase("Weekly Series Title Magazine 2015 W01 ScanFHD Digital", "Weekly Series Title Magazine", "1/2015")]
        [TestCase("Series Title Magazine - Spring 2024", "Series Title Magazine", "Spring 2024")]
        [TestCase("Series Title Magazine - Winter 2024", "Series Title Magazine", "Winter 2024")]
        [TestCase("Series Title Magazine - Fall/Winter 2024", "Series Title Magazine", "Fall/Winter 2024")]
        [TestCase("Series Title Magazine - Autumn/Winter 2024", "Series Title Magazine", "Autumn/Winter 2024")]
        [TestCase("Series Title. Magazine - Winter 2024/2025", "Series Title  Magazine", "Winter 2024/2025")]
        public void should_parse_magazine_issue_of_the_year(string postTitle, string title, string label)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.IssueLabel.Should().Be(label);
            result.ReleaseDate.Should().BeNull();
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("シリーズタイトル 2026年35号（2026年7月29日発売号） [雑誌] [CBZ]", "シリーズタイトル", "35/2026", "2026-07-29")]
        [TestCase("シリーズタイトル 2026年36・37合併号（2026年8月5日発売号） [雑誌] [EPUB]", "シリーズタイトル", "36-37/2026", "2026-08-05")]
        [TestCase("週刊シリーズタイトル 2026年36・37号[2026年8月5日発売]", "週刊シリーズタイトル", "36-37/2026", "2026-08-05")]
        [TestCase("シリーズタイトル 2026年10月号(2026年9月11日発売) [雑誌] [EPUB]", "シリーズタイトル", "10/2026", "2026-09-11")]
        [TestCase("[Intervención] Weekly Series Title Magazine - Vol. 334 [2018-07-09] [No.32 2018]", "Weekly Series Title Magazine", "32/2018", "2018-07-09")]
        [TestCase("[Intervención] Weekly Series Title Magazine - Vol. 338 [2018-08-06] [No.36-37 2018]", "Weekly Series Title Magazine", "36-37/2018", "2018-08-06")]
        [TestCase("[Intervención] Weekly Series Title Magazine - Vol. 337 [2018-12-17] [No.03 2019] [Emulated] [Repack]", "Weekly Series Title Magazine", "3/2019", "2018-12-17")]
        public void should_parse_magazine_issue_with_release_date(string postTitle, string title, string label, string releaseDate)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.IssueLabel.Should().Be(label);
            result.ReleaseDate.Should().Be(releaseDate);
            result.AbsoluteChapterNumbers.Should().BeEmpty();
        }

        [TestCase("SERIES TITLE Magazine July 2024.pdf", "SERIES TITLE Magazine", "2024-07")]
        [TestCase("Weekly Series Title Magazine - November 2024", "Weekly Series Title Magazine", "2024-11")]
        [TestCase("Series Title Magazine April 2024.pdf", "Series Title Magazine", "2024-04")]
        [TestCase("Series Title Magazine - July-August 2024", "Series Title Magazine", "2024-07")]
        [TestCase("Series Title magazine Jul Aug 2015", "Series Title magazine", "2015-07")]
        [TestCase("Series Title USA  May  June 2024   gt  [ DevCourseWeb ]", "Series Title USA", "2024-05")]
        [TestCase("Series Title Magazine Jul-Aug 2009 Double Issue (SteRipper)", "Series Title Magazine", "2009-07")]
        [TestCase("Series Title Magazine - December 2023-January 2024 [Pdf] Italian", "Series Title Magazine", "2023-12")]
        [TestCase("Series Title Magazine - December 2023 - January 2024 PDF", "Series Title Magazine", "2023-12")]
        [TestCase("Series Title Magazine. December 2010.", "Series Title Magazine", "2010-12")]
        [TestCase("series title magazine february 2014", "series title magazine", "2014-02")]
        [TestCase("SERIES TITLE Magazine – August 2019", "SERIES TITLE Magazine", "2019-08")]
        [TestCase("SERIES TITLE Magazine - March 2018 - PDF - zeke23", "SERIES TITLE Magazine", "2018-03")]
        [TestCase("Series Title Magazine - July 2024 [Pdf] Italian", "Series Title Magazine", "2024-07")]
        [TestCase("Series Title Magazine - Chapter Title (August-September 2024) [Pdf] Italian", "Series Title Magazine - Chapter Title", "2024-08")]
        [TestCase("Weekly Series Title Magazine 2024 June ScanFHD Digital", "Weekly Series Title Magazine", "2024-06")]
        [TestCase("Weekly Series Title Magazine 2024 Juni ScanFHD Digital", "Weekly Series Title Magazine", "2024-06")]
        [TestCase("Weekly Series Title Magazine 2024 6월 ScanFHD Digital", "Weekly Series Title Magazine", "2024-06")]
        [TestCase("Weekly Series Title Magazine 2024 июнь ScanFHD Digital", "Weekly Series Title Magazine", "2024-06")]
        [TestCase("Monthly Series Title Magazine 2024 Mai ScanFHD Digital", "Monthly Series Title Magazine", "2024-05")]
        [TestCase("Monthly Series Title Magazine 2024 mai ScanFHD Digital", "Monthly Series Title Magazine", "2024-05")]
        [TestCase("Monthly Series Title Magazine 2024 5월 ScanFHD Digital", "Monthly Series Title Magazine", "2024-05")]
        [TestCase("Monthly Series Title Magazine 2024 май ScanFHD Digital", "Monthly Series Title Magazine", "2024-05")]
        [TestCase("Series Title Magazine - August 17 2024 [true-pdf]", "Series Title Magazine", "2024-08-17")]
        [TestCase("Series Title Magazine - January 20 2024 - True PDF", "Series Title Magazine", "2024-01-20")]
        [TestCase("The Series Title Magazine January 14, 2024.pdf", "The Series Title Magazine", "2024-01-14")]
        [TestCase("The Series Title Magazine November 3, 2024.pdf", "The Series Title Magazine", "2024-11-03")]
        [TestCase("Series Title Magazine's - January 29, 2024 PDF", "Series Title Magazine's", "2024-01-29")]
        [TestCase("Series Title Magazine - November 12, 2024", "Series Title Magazine", "2024-11-12")]
        [TestCase("[LuCaZ] Weekly Series Title Magazine - Vol. 334 [2018-07-09]", "Weekly Series Title Magazine", "2018-07-09")]
        [TestCase("[LuCaZ] Weekly Series Title Magazine - Vol. 338 [2018-08-06]", "Weekly Series Title Magazine", "2018-08-06")]
        public void should_parse_magazine_cover_date(string postTitle, string title, string releaseDate)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.ReleaseDate.Should().Be(releaseDate);
            result.IssueLabel.Should().BeNull();
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("SERIES TITLE Magazine  Number 548 - December 2017", "SERIES TITLE Magazine", 548)]
        [TestCase("SERIES TITLE Magazine - Issue 544, April 2017 - True PDF - 3525 [ECLiPSE]", "SERIES TITLE Magazine", 544)]
        [TestCase("SERIES TITLE Magazine - No. 01, June 2018", "SERIES TITLE Magazine", 1)]
        [TestCase("SERIES TITLE Magazine #001 Oct-Nov 1952 PDF", "SERIES TITLE Magazine", 1)]
        [TestCase("Series Title Magazine Issue 280, March 2024.pdf", "Series Title Magazine", 280)]
        [TestCase("Series Title - Issue 312 March 2024 PDF", "Series Title", 312)]
        [TestCase("Series Title Magazine #228 2019-05", "Series Title Magazine", 228)]
        [TestCase("Series Title Magazine Vol. 26, Issue 05, February 08, 2024.pdf", "Series Title Magazine", 5)]
        public void should_prefer_issue_number_over_cover_date(string postTitle, string title, int issue)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().Equal(issue);
            result.IssueLabel.Should().BeNull();
        }

        [TestCase("Series Title... [GORILLA Maple] (Monthly Series Title Magazine 1995-11) (Taniguchi Scanlations)")]
        [TestCase("Other Series, [GORILLA Maple] (Monthly Series Title Magazine 1998-01) (Taniguchi Scanlations)")]
        public void should_not_parse_magazine_origin_of_a_scanlation_as_issue(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result?.AbsoluteChapterNumbers.Should().BeEmpty();
            result?.IssueLabel.Should().BeNull();
            result?.ReleaseDate.Should().BeNull();
        }

        [TestCase("シリーズタイトル's magazine 2019年7月号増刊 2019 SUMMER SPECIAL 号外 シリーズタイトル!総合マガジンスタート!応援スペシャル号 雑誌")]
        public void should_not_parse_magazine_supplement_as_regular_issue(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle)?.IssueLabel.Should().NotBe("7/2019");
        }
    }
}
