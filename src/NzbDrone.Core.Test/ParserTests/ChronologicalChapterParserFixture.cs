using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Expansive;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class ChronologicalChapterParserFixture : CoreTest
    {
        // Daily release patterns
        [TestCase("Series Title 2011 04 18 Chapter Title Scan720p", "Series Title", 2011, 04, 18)]
        [TestCase("Weekly Series Series 2011 04 15 ScanFHD Digital", "Weekly Series Series", 2011, 04, 15)]
        [TestCase("Weekly.Series.Series.2010.10.11.Chapter.Title.Digital-MW", "Weekly Series Series", 2010, 10, 11)]
        [TestCase("Weekly Series Series - 2011-04-12 - Chapter Title", "Weekly Series Series", 2011, 04, 12)]
        [TestCase("2011.01.10 - Weekly Series Series - Scan 720p.cbz", "", 2011, 1, 10)]
        [TestCase("2011.03.13 - Weekly Series Series - Scan HD.cbz", "", 2011, 3, 13)]
        [TestCase("Weekly Series Series - 2011-06-16 - Work Title, \"Special\" Side Story, Extra with Bonus", "Weekly Series Series", 2011, 6, 16)]
        [TestCase("2020.Weekly.Series.Series.2012.16.02.Digital.ScanSD-C4TV", "2020 Weekly Series Series", 2012, 2, 16)]
        [TestCase("2020.Weekly.Series.Series.2012.13.02.Digital.ScanSD-C4TV", "2020 Weekly Series Series", 2012, 2, 13)]
        [TestCase("2020.Weekly.Series.Series.2011.12.02.Digital.ScanSD-C4TV", "2020 Weekly Series Series", 2011, 12, 2)]
        [TestCase("Series Title - 2013-10-30 - Chapter Title (1) [Scan-HD]", "Series Title", 2013, 10, 30)]
        [TestCase("The_Series_US_04.28.2014_scan.Digital.cbz", "The Series US", 2014, 4, 28)]
        [TestCase("Monthly.Series.Magazine.140722.ScanHD.Digital-YesScans", "Monthly Series Magazine", 2014, 07, 22)]
        [TestCase("Monthly_Series_Magazine_140722_ScanHD_Digital-YesScans", "Monthly Series Magazine", 2014, 07, 22)]
        [TestCase("The Weekly Series 2015 02 09 Digital", "The Weekly Series", 2015, 2, 9)]
        [TestCase("Series_Magazine_2018_06_22_Guest_Artist_Scan720p-MeGusta", "Series Magazine", 2018, 6, 22)]
        [TestCase("20161024- Series Payback.21x41_Scan.HD.cbz", "", 2016, 10, 24)]
        [TestCase("2018-11-14.ScanFHD.all.cbz", "", 2018, 11, 14)]
        [TestCase("2019_08_20_ScanFHD_all.cbz", "", 2019, 8, 20)]
        [TestCase("Series and Title 20201013 Ch7432 [ScanHD Digital]", "Series and Title", 2020, 10, 13)]
        [TestCase("Series Title (1955) - 1954-01-23 05 00 00 - Chapter for Sale.cbz", "Series Title (1955)", 1954, 1, 23)]
        [TestCase("Series Title - 30-04-2024 ScanFHD Digital", "Series Title", 2024, 4, 30)]
        [TestCase("Series Weekly Edition Ch76 2024 08 08 ScanFHD Digital-ScanGrp [TJET]", "Series Weekly Edition", 2024, 8, 8)]
        [TestCase("Series.Title.13.02.2025.ScanFHD.Digital", "Series Title", 2025, 2, 13)]

        [TestCase("Series.2025.09.01.The.170.Million.Pound.Diamond.Scam.ScanFHD.Digital-ScanGrp", "Series", 2025, 9, 1)]
        [TestCase("Series.2025.09.01.The.Million.Pound.Diamond.Scam.ScanFHD.Digital-ScanGrp", "Series", 2025, 9, 1)]
        [TestCase("Series Title - 2026-07-03 - Chapter Title 2026 [ScanFHD Digital]-RlsGrp", "Series Title", 2026, 7, 3)]
        [TestCase("Series Title - 2026-07-03 - Friday July 3 2026 [ScanFHD Digital]-RlsGrp", "Series Title", 2026, 7, 3)]
        [TestCase("Series Title - 2026-07-03 - Recap 2025 Part 2 [ScanFHD Digital]-RlsGrp", "Series Title", 2026, 7, 3)]
        [TestCase("Series Title - 2026-07-03 - Look Back At 2025 Part.1", "Series Title", 2026, 7, 3)]

        // Weekly manga release patterns
        [TestCase("Weekly.Shonen.Jump.2024.01.15.Scan.720p-JumpRips", "Weekly Shonen Jump", 2024, 1, 15)]
        [TestCase("Weekly Shonen Magazine - 2023-12-06 - Scan FHD.cbz", "Weekly Shonen Magazine", 2023, 12, 6)]
        [TestCase("Biweekly.Series.Times.2024.03.01.Digital.FHD-SeriesDL", "Biweekly Series Times", 2024, 3, 1)]

        // Monthly manga release patterns
        [TestCase("Monthly.Shonen.Gangan.2024.02.12.Scan.1080P-GanganRips", "Monthly Shonen Gangan", 2024, 2, 12)]
        [TestCase("Monthly Afternoon - 2023-11-25 - Digital HD.cbz", "Monthly Afternoon", 2023, 11, 25)]

        // Monthly release patterns using month names
        [TestCase("Weekly Shonen Jump 2024 June ScanFHD Digital", "Weekly Shonen Jump", 2024, 6, 1)]
        [TestCase("Weekly Shonen Jump 2024 Juni ScanFHD Digital", "Weekly Shonen Jump", 2024, 6, 1)]
        [TestCase("Weekly Shonen Jump 2024 6月 ScanFHD Digital", "Weekly Shonen Jump", 2024, 6, 1)]
        [TestCase("Weekly Shonen Jump 2024 6월 ScanFHD Digital", "Weekly Shonen Jump", 2024, 6, 1)]
        [TestCase("Weekly Shonen Jump 2024 июнь ScanFHD Digital", "Weekly Shonen Jump", 2024, 6, 1)]
        [TestCase("Monthly Shonen Gangan 2024 Mai ScanFHD Digital", "Monthly Shonen Gangan", 2024, 5, 1)]
        [TestCase("Monthly Shonen Gangan 2024 5月 ScanFHD Digital", "Monthly Shonen Gangan", 2024, 5, 1)]
        [TestCase("Monthly Shonen Gangan 2024 mai ScanFHD Digital", "Monthly Shonen Gangan", 2024, 5, 1)]
        [TestCase("Monthly Shonen Gangan 2024 5월 ScanFHD Digital", "Monthly Shonen Gangan", 2024, 5, 1)]
        [TestCase("Monthly Shonen Gangan 2024 май ScanFHD Digital", "Monthly Shonen Gangan", 2024, 5, 1)]

        // Weekly release patterns using week numbers
        [TestCase("Weekly Shonen Jump 2024 W32 ScanFHD Digital", "Weekly Shonen Jump", 2024, 8, 5)]
        [TestCase("Weekly Shonen Jump 2024 week 32 ScanFHD Digital", "Weekly Shonen Jump", 2024, 8, 5)]
        [TestCase("Weekly Shonen Jump 2024 Woche 10 ScanFHD Digital", "Weekly Shonen Jump", 2024, 3, 4)]
        [TestCase("Weekly Shonen Jump 1990 22주 ScanFHD Digital", "Weekly Shonen Jump", 1990, 5, 28)]
        [TestCase("Weekly Shonen Jump 2024 32周 ScanFHD Digital", "Weekly Shonen Jump", 2024, 8, 5)]
        [TestCase("Weekly Shonen Jump 2024 32 неделя ScanFHD Digital", "Weekly Shonen Jump", 2024, 8, 5)]
        [TestCase("Weekly Shonen Jump 2024 32# ScanFHD Digital", "Weekly Shonen Jump", 2024, 8, 5)]
        [TestCase("Weekly Shonen Jump 2015 W01 ScanFHD Digital", "Weekly Shonen Jump", 2014, 12, 29)]
        [TestCase("Weekly Shonen Jump 2020 W01 ScanFHD Digital", "Weekly Shonen Jump", 2019, 12, 30)]

        public void should_parse_chronological_chapter(string postTitle, string title, int year, int month, int day)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            var releaseDate = new DateTime(year, month, day);
            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.ReleaseDate.Should().Be(releaseDate.ToString(Work.RELEASE_DATE_FORMAT));
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("Series.Title.2015.09.07.Part1.ScanHD.Digital-Ocularr", "Series Title", 2015, 9, 7, 1)]
        [TestCase("Series.Title.2015.09.07.Part2.ScanHD.Digital-Ocularr", "Series Title", 2015, 9, 7, 2)]
        [TestCase("Series.Title.2015.09.07.Part.1.ScanHD.Digital-Ocularr", "Series Title", 2015, 9, 7, 1)]
        [TestCase("Series.Title.2015.09.07.Part.2.ScanHD.Digital-Ocularr", "Series Title", 2015, 9, 7, 2)]
        public void should_parse_chronological_chapter_with_multiple_parts(string postTitle, string title, int year, int month, int day, int part)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            var releaseDate = new DateTime(year, month, day);
            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.ReleaseDate.Should().Be(releaseDate.ToString(Work.RELEASE_DATE_FORMAT));
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
            result.DailyPart.Should().Be(part);
        }

        [TestCase("Weekly Series Series {year} {month} {day} Chapter Title ScanHD")]
        [TestCase("Weekly Series Series {year} {month} {day} ScanFHD Digital")]
        [TestCase("Weekly.Series.Series.{year}.{month}.{day}.Chapter.Title.Digital-MW")]
        [TestCase("Weekly Series Series - {year}-{month}-{day} - Chapter Title")]
        [TestCase("{year}.{month}.{day} - Weekly Series Series - Scan HD.cbz")]
        [TestCase("Weekly Series Series - {year}-{month}-{day} - Work Title, \"Special\" Side Story, Extra with Bonus")]
        [TestCase("2020.NZ.{year}.{month}.{day}.Digital.ScanSD-C4TV")]
        public void should_not_accept_ancient_chronological_series(string title)
        {
            var yearTooLow = title.Expand(new { year = 1950, month = 10, day = 14 });
            Parser.Parser.ParseTitle(yearTooLow).Should().BeNull();
        }

        [TestCase("Weekly Series Series {year} {month} {day} Chapter Title ScanHD")]
        [TestCase("Weekly Series Series {year} {month} {day} ScanFHD Digital")]
        [TestCase("Weekly.Series.Series.{year}.{month}.{day}.Chapter.Title.Digital-MW")]
        [TestCase("Weekly Series Series - {year}-{month}-{day} - Chapter Title")]
        [TestCase("{year}.{month}.{day} - Weekly Series Series - Scan HD.cbz")]
        [TestCase("Weekly Series Series - {year}-{month}-{day} - Work Title, \"Special\" Side Story, Extra with Bonus")]
        [TestCase("2020.NZ.{year}.{month}.{day}.Digital.ScanSD-C4TV")]
        public void should_accept_dates_within_future_limit(string title)
        {
            var twoDaysFromNow = DateTime.Now.AddDays(2);

            var validDate = title.Expand(new { year = twoDaysFromNow.Year, month = twoDaysFromNow.Month.ToString("00"), day = twoDaysFromNow.Day.ToString("00") });

            var result = Parser.Parser.ParseTitle(validDate);

            result.Should().NotBeNull();
            result.ReleaseDate.Should().NotBeNull();
            result.ReleaseDate.Should().Be(twoDaysFromNow.ToString(Work.RELEASE_DATE_FORMAT));
        }

        [TestCase(7)]
        [TestCase(14)]
        public void should_parse_chapters_released_before_their_release_date(int days)
        {
            var releaseDate = DateTime.Today.AddDays(days);
            var title = string.Format("Weekly.Series.Series.{0:yyyy.MM.dd}.Chapter.Title.Digital-MW", releaseDate);

            Parser.Parser.ParseTitle(title).ReleaseDate.Should().Be(releaseDate.ToString(Work.RELEASE_DATE_FORMAT));
        }

        [TestCase(15)]
        [TestCase(366)]
        public void should_not_parse_dates_beyond_future_limit(int days)
        {
            var releaseDate = DateTime.Today.AddDays(days);
            var title = string.Format("Weekly.Series.Series.{0:yyyy.MM.dd}.Chapter.Title.Digital-MW", releaseDate);

            Parser.Parser.ParseTitle(title).Should().BeNull();
        }

        [TestCase("Tmc - Quotidien - 05-06-2024 ScanFHD Digital")]
        [TestCase("Series.Title.12.02.2025.ScanFHD.Digital")]
        public void should_not_parse_ambiguous_chronological_chapter(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle).Should().BeNull();
        }

        [TestCase("Series 5th Mar 2025 ScanFHD (Deep61)", "Series", 2025, 3, 5)]
        [TestCase("Series 31st Jan 2025 ScanFHD (Deep61)", "Series", 2025, 1, 31)]
        [TestCase("Series 23rd Feb 2024 (Deep61)", "Series", 2024, 2, 23)]
        public void should_parse_chronological_chapter_using_short_month_format(string postTitle, string title, int year, int month, int day)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            var releaseDate = new DateTime(year, month, day);
            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.ReleaseDate.Should().Be(releaseDate.ToString(Work.RELEASE_DATE_FORMAT));
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
        }
    }
}
