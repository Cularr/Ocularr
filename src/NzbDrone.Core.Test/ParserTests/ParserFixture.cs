using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class ParserFixture : CoreTest
    {
        [TestCase("Series Title - 4x05 - Title", "seriestitle")]
        [TestCase("Series & Title - 4x05 - Title", "seriestitle")]
        [TestCase("Bad Format", "badformat")]
        [TestCase("Mad Series - Volume 1 [Retail720p]", "madseries")]
        [TestCase("Mad Series - Volume 1 [RetailFHD]", "madseries")]
        [TestCase("The Daily Series -", "thedailyseries")]
        [TestCase("The Series Bros. (2006)", "theseriesbros2006")]
        [TestCase("Series (2011)", "series2011")]
        [TestCase("Series Time v02 Scan720p Scan-CRON", "seriestime")]
        [TestCase("Series Title 0", "seriestitle0")]
        [TestCase("Series of the Day", "seriesday")]
        [TestCase("Series of the Day 2", "seriesday2")]
        [TestCase("[ www.Torrenting.com ] - Series.v03.Ch.014.ScanHD.Scan-DIMENSION", "series")]
        [TestCase("www.Torrenting.com - Series.v03.Ch.014.ScanHD.Scan-DIMENSION", "series")]
        [TestCase("Series.v02.Ch.009.ScanSD-2HD [eztv]-[rarbg.com]", "series")]
        [TestCase("Series.911.v01.Retail-DEEP", "series911")]
        [TestCase("www.Torrenting.org - Series.v03.Ch.014.ScanHD.Scan-DIMENSION", "series")]
        public void should_parse_series_name(string postTitle, string title)
        {
            var result = Parser.Parser.ParseSeriesName(postTitle).CleanSeriesTitle();
            result.Should().Be(title.CleanSeriesTitle());
        }

        [TestCase("Series v03.Ch.014 ScanHD Scan-DIMENSION", "Series")]
        [TestCase("Series.v03.Ch.014.ScanHD.Scan-DIMENSION", "Series")]
        [TestCase("Series-v03.Ch.014-ScanHD-Scan-DIMENSION", "Series")]
        [TestCase("Series_v03_Ch_014_ScanHD_Scan-DIMENSION", "Series")]
        [TestCase("Series 2022 v03.Ch.014 ScanHD Scan-DIMENSION", "Series", 2022)]
        [TestCase("Series (2022) v03.Ch.014 ScanHD Scan-DIMENSION", "Series", 2022)]
        [TestCase("Series.2022.v03.Ch.014.ScanHD.Scan-DIMENSION", "Series", 2022)]
        [TestCase("Series-2022-v03.Ch.014-ScanHD-Scan-DIMENSION", "Series", 2022)]
        [TestCase("Series_2022_v03_Ch_014_ScanHD_Scan-DIMENSION", "Series", 2022)]
        [TestCase("1234 v03.Ch.014 ScanHD Scan-DIMENSION", "1234")]
        [TestCase("1234.v03.Ch.014.ScanHD.Scan-DIMENSION", "1234")]
        [TestCase("1234-v03.Ch.014-ScanHD-Scan-DIMENSION", "1234")]
        [TestCase("1234_v03_Ch_014_ScanHD_Scan-DIMENSION", "1234")]
        [TestCase("1234 2022 v03.Ch.014 ScanHD Scan-DIMENSION", "1234", 2022)]
        [TestCase("1234 (2022) v03.Ch.014 ScanHD Scan-DIMENSION", "1234", 2022)]
        [TestCase("1234.2022.v03.Ch.014.ScanHD.Scan-DIMENSION", "1234", 2022)]
        [TestCase("1234-2022-v03.Ch.014-ScanHD-Scan-DIMENSION", "1234", 2022)]
        [TestCase("1234_2022_v03_Ch_014_ScanHD_Scan-DIMENSION", "1234", 2022)]
        public void should_parse_series_title_info(string postTitle, string titleWithoutYear, int year = 0)
        {
            var seriesTitleInfo = Parser.Parser.ParseTitle(postTitle).SeriesTitleInfo;
            seriesTitleInfo.TitleWithoutYear.Should().Be(titleWithoutYear);
            seriesTitleInfo.Year.Should().Be(year);
        }

        [TestCase("Series Title (2020-2021) v01 (Digital) (1r0n)", " (Digital) (1r0n)")]
        [TestCase("Who Am I? v02 (Digital) [ENG]", " (Digital) [ENG]")]
        [TestCase("Series [] v03 [ITA]", " [ITA]")]
        [TestCase("Title [ScanHD] v04 [ITA]", " [ITA]")]
        [TestCase("www.site.com - Title v05 [ITA]", " [ITA]")]
        [TestCase("series-v01.com - series-v01 [ITA]", " [ITA]")]
        [TestCase("Series.240101.ENG.release-group.240101.extra.cbz", ".ENG.release-group.240101.extra")]
        public void should_take_release_tokens_from_original_title_positions(string postTitle, string tokens)
        {
            Parser.Parser.ParseTitle(postTitle).ReleaseTokens.Should().Be(tokens);
        }

        [Test]
        public void should_remove_accents_from_title()
        {
            const string title = "Seri\u00E0es";

            title.CleanSeriesTitle().Should().Be("seriaes");
        }

        [TestCase("Ocularr Series - Series Title : 02 Road From Code [v04].cbz")]
        public void should_clean_up_invalid_path_characters(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle);
        }

        [TestCase("[scnzbefnet][509103] 2.Developers.Series.v03.Ch.018.ScanHD.Scan-DIMENSION", "2 Developers Series")]
        public void should_remove_request_info_from_title(string postTitle, string title)
        {
            Parser.Parser.ParseTitle(postTitle).SeriesTitle.Should().Be(title);
        }

        [TestCase("Series.v01.Ch.002.Chained.Title.cbz")]
        [TestCase("Comic - v01.Ch.001 - Title.cbr")]
        public void should_parse_quality_from_extension(string title)
        {
            Parser.Parser.ParseTitle(title).Quality.Quality.Should().NotBe(Quality.Unknown);
            Parser.Parser.ParseTitle(title).Quality.SourceDetectionSource.Should().Be(QualityDetectionSource.Extension);
            Parser.Parser.ParseTitle(title).Quality.ResolutionDetectionSource.Should().Be(QualityDetectionSource.Unknown);
        }

        [TestCase("Series.v01.Ch.002.Chained.Title.cbz", "Series.v01.Ch.002.Chained.Title")]
        public void should_parse_releasetitle(string path, string releaseTitle)
        {
            var result = Parser.Parser.ParseTitle(path);
            result.ReleaseTitle.Should().Be(releaseTitle);
        }

        [TestCase("Название серии: Название серии (Series: Legacy) v02.Ch.001 (2023) Digital ScanFHD Ukr/Eng", "Название серии: Название серии", "Series: Legacy")]
        [TestCase("Название серии: Название серии / Series: Legacy / v02.Ch.001-004 of 10 (2023) Digital ScanFHD Ukr/Eng", "Название серии: Название серии", "Series: Legacy")]
        [TestCase("Название серии: Название серии AKA Series: Legacy v02 ScanFHD Digital-APEX", "Название серии: Название серии", "Series: Legacy")]
        [TestCase("Название.серии.AKA.Series.Legacy.v02.ScanFHD.Digital-APEX", "Название серии", "Series Legacy")]
        [TestCase("[Judas] Series E (Series J) (Volume 04) [Retail ScanFHD] (Batch)", "Series E", "Series J")]
        [TestCase("Serie / Series [v01.Ch.002] [MULTI] [ScanFHD] [Digital]", "Serie", "Series")]
        public void should_parse_multiple_series_titles(string postTitle, params string[] titles)
        {
            var seriesTitleInfo = Parser.Parser.ParseTitle(postTitle).SeriesTitleInfo;
            seriesTitleInfo.AllTitles.Should().BeEquivalentTo(titles);
        }

        [TestCase("[Reza] Series in Russian - v01.Ch.008 [Digital ScanFHD] (Alternate Title Russiago de Series Title no Other-san)", "Unknown")]
        public void should_parse_language_after_parsing_title(string postTitle, string expectedLanguage)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Languages.Count.Should().Be(1);
            result.Languages.Should().Contain((Language)expectedLanguage);
        }
    }
}
