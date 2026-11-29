using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class MagazineIssueParserFixture : CoreTest
    {
        [TestCase("(一般コミック・雑誌) 月刊少年エース 2017年9月号 (comic) monthly shonen ace 2017-9", "月刊少年エース", "9/2017")]
        [TestCase("ヤングガンガン 2014年17月号 Complete (Young Gangan 2014-17)", "ヤングガンガン", "17/2014")]
        [TestCase("ヤングガンガン 2014年17月号 [Young Gangan 2014-17]", "ヤングガンガン", "17/2014")]
        [TestCase("Young Gangan 2014-17 [ヤングガンガン 2014年17月号 Complete]", "Young Gangan", "17/2014")]
        [TestCase("Young Gangan 2011.15", "Young Gangan", "15/2011")]
        [TestCase("Uncut Magazine - 2013.02 - Honky Tonk Heroes - The Music That In", "Uncut Magazine", "2/2013")]
        [TestCase("週刊ヤングマガジン 2019年24号 [Weekly Young Magazine 2019-24]", "週刊ヤングマガジン", "24/2019")]
        [TestCase("週刊ヤングマガジン 2019年36-37号 [Weekly Young Magazine 2019-36-37]", "週刊ヤングマガジン", "36-37/2019")]
        [TestCase("ヤングマガジン 2022年02-03号 [Weekly Young Magazine 2022-02-03] [comics888]", "ヤングマガジン", "2-3/2022")]
        [TestCase("週刊少年ジャンプ 2018年32号 [Weekly Shonen Jump 2018-32]", "週刊少年ジャンプ", "32/2018")]
        [TestCase("週刊少年ジャンプ 2018年36・37合併号 [Weekly Shonen Jump 2018-36-37]", "週刊少年ジャンプ", "36-37/2018")]
        [TestCase("週刊少年マガジン2019年17号 [Weekly Shonen Magazine 2019-17]", "週刊少年マガジン", "17/2019")]
        [TestCase("週刊少年マガジン2019年3０号 [Weekly Shonen Magazine 2019-3０]", "週刊少年マガジン", "30/2019")]
        [TestCase("アフタヌーン ２０２４年３月号.zip", "アフタヌーン", "3/2024")]
        [TestCase("[雑誌] 月刊ビッグガンガン 2017年03月号 [Monthly Big Gangan 2017-03]", "月刊ビッグガンガン", "3/2017")]
        [TestCase("[雑誌] ヤングガンガン 2017年16号 [Young Gangan 2017-16]", "ヤングガンガン", "16/2017")]
        [TestCase("[Afang Raw] デジタル版月刊少年ガンガン 2020年6月号 (Monthly Shonen Gangan 06-2020)", "月刊少年ガンガン", "6/2020")]
        [TestCase("ヤングガンガン 2020年 No.08 [Young Gangan 2020-08]", "ヤングガンガン", "8/2020")]
        [TestCase("Live Interactive Japanese Magazine 互動日本語 2019年12月", "Live Interactive Japanese Magazine 互動日本語", "12/2019")]
        [TestCase("月刊ドラゴンエイジ 2020年10月 [Monthly Dragon Age 2020 #10]", "月刊ドラゴンエイジ", "10/2020")]
        [TestCase("アフタヌーン 2014年12月 Monthly Afternoon 2014-12 ebook digital rip 1600px PNG", "アフタヌーン", "12/2014")]
        [TestCase("月刊ビッグガンガン 2020 Vol.05 [Monthly BIG GANGAN 2020-05]", "月刊ビッグガンガン", "5/2020")]
        [TestCase("月刊ビッグガンガン 2020 Vol.09 [Monthly BIG GANGAN 2020-09]", "月刊ビッグガンガン", "9/2020")]
        [TestCase("Weekly Shonen Jump 2024 W32 ScanFHD Digital", "Weekly Shonen Jump", "32/2024")]
        [TestCase("Weekly Shonen Jump 2024 week 32 ScanFHD Digital", "Weekly Shonen Jump", "32/2024")]
        [TestCase("Weekly Shonen Jump 2024 Woche 10 ScanFHD Digital", "Weekly Shonen Jump", "10/2024")]
        [TestCase("Weekly Shonen Jump 1990 22주 ScanFHD Digital", "Weekly Shonen Jump", "22/1990")]
        [TestCase("Weekly Shonen Jump 2024 32周 ScanFHD Digital", "Weekly Shonen Jump", "32/2024")]
        [TestCase("Weekly Shonen Jump 2024 32 неделя ScanFHD Digital", "Weekly Shonen Jump", "32/2024")]
        [TestCase("Weekly Shonen Jump 2024 32# ScanFHD Digital", "Weekly Shonen Jump", "32/2024")]
        [TestCase("Weekly Shonen Jump 2015 W01 ScanFHD Digital", "Weekly Shonen Jump", "1/2015")]
        [TestCase("Threads Magazine - Spring 2024", "Threads Magazine", "Spring 2024")]
        [TestCase("Wildflower Magazine - Winter 2024", "Wildflower Magazine", "Winter 2024")]
        [TestCase("Luxury Pools Magazine - Fall/Winter 2024", "Luxury Pools Magazine", "Fall/Winter 2024")]
        [TestCase("Odalisque Magazine - Autumn/Winter 2024", "Odalisque Magazine", "Autumn/Winter 2024")]
        [TestCase("Inc. Magazine - Winter 2024/2025", "Inc  Magazine", "Winter 2024/2025")]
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

        [TestCase("週刊少年サンデー 2026年35号（2026年7月29日発売号） [雑誌] [CBZ]", "週刊少年サンデー", "35/2026", "2026-07-29")]
        [TestCase("週刊少年サンデー 2026年36・37合併号（2026年8月5日発売号） [雑誌] [EPUB]", "週刊少年サンデー", "36-37/2026", "2026-08-05")]
        [TestCase("週刊少年マガジン 2026年36・37号[2026年8月5日発売]", "週刊少年マガジン", "36-37/2026", "2026-08-05")]
        [TestCase("ゲッサン 2026年10月号(2026年9月11日発売) [雑誌] [EPUB]", "ゲッサン", "10/2026", "2026-09-11")]
        [TestCase("[Intervención] Weekly Shonen Jump - Vol. 334 [2018-07-09] [No.32 2018]", "Weekly Shonen Jump", "32/2018", "2018-07-09")]
        [TestCase("[Intervención] Weekly Shonen Jump - Vol. 338 [2018-08-06] [No.36-37 2018]", "Weekly Shonen Jump", "36-37/2018", "2018-08-06")]
        [TestCase("[Intervención] Weekly Shonen Jump - Vol. 337 [2018-12-17] [No.03 2019] [Emulated] [Repack]", "Weekly Shonen Jump", "3/2019", "2018-12-17")]
        public void should_parse_magazine_issue_with_release_date(string postTitle, string title, string label, string releaseDate)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.IssueLabel.Should().Be(label);
            result.ReleaseDate.Should().Be(releaseDate);
            result.AbsoluteChapterNumbers.Should().BeEmpty();
        }

        [TestCase("AI Magazine July 2024.pdf", "AI Magazine", "2024-07")]
        [TestCase("AW Athletics Weekly Magazine - November 2024", "AW Athletics Weekly Magazine", "2024-11")]
        [TestCase("Cyber Defense Magazine April 2024.pdf", "Cyber Defense Magazine", "2024-04")]
        [TestCase("Artixxx Magazine Europe - July-August 2024", "Artixxx Magazine Europe", "2024-07")]
        [TestCase("Foreign Affairs magazine Jul Aug 2015", "Foreign Affairs magazine", "2015-07")]
        [TestCase("Playboy Magazine Jul-Aug 2009 Double Issue (SteRipper)", "Playboy Magazine", "2009-07")]
        [TestCase("Gatto Magazine - December 2023-January 2024 [Pdf] Italian", "Gatto Magazine", "2023-12")]
        [TestCase("Food and Wine Magazine - December 2023 - January 2024 PDF", "Food and Wine Magazine", "2023-12")]
        [TestCase("Uncut Magazine. December 2010.", "Uncut Magazine", "2010-12")]
        [TestCase("uncut magazine february 2014", "uncut magazine", "2014-02")]
        [TestCase("MAD Magazine – August 2019", "MAD Magazine", "2019-08")]
        [TestCase("MAD Magazine - March 2018 - PDF - zeke23", "MAD Magazine", "2018-03")]
        [TestCase("Win Magazine - July 2024 [Pdf] Italian", "Win Magazine", "2024-07")]
        [TestCase("Win Magazine - Manuale di Hacking (August-September 2024) [Pdf] Italian", "Win Magazine - Manuale di Hacking", "2024-08")]
        [TestCase("Weekly Shonen Jump 2024 June ScanFHD Digital", "Weekly Shonen Jump", "2024-06")]
        [TestCase("Weekly Shonen Jump 2024 Juni ScanFHD Digital", "Weekly Shonen Jump", "2024-06")]
        [TestCase("Weekly Shonen Jump 2024 6월 ScanFHD Digital", "Weekly Shonen Jump", "2024-06")]
        [TestCase("Weekly Shonen Jump 2024 июнь ScanFHD Digital", "Weekly Shonen Jump", "2024-06")]
        [TestCase("Monthly Shonen Gangan 2024 Mai ScanFHD Digital", "Monthly Shonen Gangan", "2024-05")]
        [TestCase("Monthly Shonen Gangan 2024 mai ScanFHD Digital", "Monthly Shonen Gangan", "2024-05")]
        [TestCase("Monthly Shonen Gangan 2024 5월 ScanFHD Digital", "Monthly Shonen Gangan", "2024-05")]
        [TestCase("Monthly Shonen Gangan 2024 май ScanFHD Digital", "Monthly Shonen Gangan", "2024-05")]
        [TestCase("New Scientist Magazine - August 17 2024 [true-pdf]", "New Scientist Magazine", "2024-08-17")]
        [TestCase("New Scientist Magazine - January 20 2024 - True PDF", "New Scientist Magazine", "2024-01-20")]
        [TestCase("The New York Times Magazine January 14, 2024.pdf", "The New York Times Magazine", "2024-01-14")]
        [TestCase("The New York Times Magazine November 3, 2024.pdf", "The New York Times Magazine", "2024-11-03")]
        [TestCase("Barron's Magazine - January 29, 2024 PDF", "Barron's Magazine", "2024-01-29")]
        [TestCase("Yours Magazine UK - November 12, 2024", "Yours Magazine UK", "2024-11-12")]
        [TestCase("[LuCaZ] Weekly Shonen Jump - Vol. 334 [2018-07-09]", "Weekly Shonen Jump", "2018-07-09")]
        [TestCase("[LuCaZ] Weekly Shonen Jump - Vol. 338 [2018-08-06]", "Weekly Shonen Jump", "2018-08-06")]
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

        [TestCase("MAD Magazine  Number 548 - December 2017", "MAD Magazine", 548)]
        [TestCase("MAD Magazine - Issue 544, April 2017 - True PDF - 3525 [ECLiPSE]", "MAD Magazine", 544)]
        [TestCase("MAD Magazine - No. 01, June 2018", "MAD Magazine", 1)]
        [TestCase("MAD Magazine #001 Oct-Nov 1952 PDF", "MAD Magazine", 1)]
        [TestCase("Linux Magazine USA Issue 280, March 2024.pdf", "Linux Magazine USA", 280)]
        [TestCase("Linux Format - Issue 312 March 2024 PDF", "Linux Format", 312)]
        [TestCase("Megami Magazine #228 2019-05", "Megami Magazine", 228)]
        [TestCase("Shares Magazine Vol. 26, Issue 05, February 08, 2024.pdf", "Shares Magazine", 5)]
        public void should_prefer_issue_number_over_cover_date(string postTitle, string title, int issue)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().Equal(issue);
            result.IssueLabel.Should().BeNull();
        }

        [TestCase("From the Beyond... [MIKOMO Koji] (Monthly Afternoon 1995-11) (Taniguchi Scanlations)")]
        [TestCase("Where on When, [MIKOMO Koji] (Monthly Afternoon 1998-01) (Taniguchi Scanlations)")]
        public void should_not_parse_magazine_origin_of_a_scanlation_as_issue(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result?.AbsoluteChapterNumbers.Should().BeEmpty();
            result?.IssueLabel.Should().BeNull();
            result?.ReleaseDate.Should().BeNull();
        }

        [TestCase("電撃G's magazine 2019年7月号増刊 2019 SUMMER SPECIAL 号外 ラブライブ!総合マガジンスタート!応援スペシャル号 雑誌")]
        public void should_not_parse_magazine_supplement_as_regular_issue(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle)?.IssueLabel.Should().NotBe("7/2019");
        }
    }
}
