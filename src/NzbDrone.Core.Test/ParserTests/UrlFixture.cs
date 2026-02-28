using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class UrlFixture : CoreTest
    {
        [TestCase("[www.test.com] - Series.v03.Ch.014.Scan.720p-DIMENSION", "Series")]
        [TestCase("test.net - Series.v03.Ch.014.Scan.720p-DIMENSION", "Series")]
        [TestCase("[www.test-hyphen.com] - Series.v03.Ch.014.Scan.HD-DIMENSION", "Series")]
        [TestCase("www.test123.org - Series.v03.Ch.014.Scan.HD-DIMENSION", "Series")]
        [TestCase("[test.co.uk] - Series.v03.Ch.014.Scan.HD-DIMENSION", "Series")]
        [TestCase("www.test-hyphen.net.au - Series.v03.Ch.014.Scan.HD-DIMENSION", "Series")]
        [TestCase("[www.test123.co.nz] - Series.v03.Ch.014.Scan.1080p-DIMENSION", "Series")]
        [TestCase("test-hyphen123.org.au - Series.v03.Ch.014.Scan.HD-DIMENSION", "Series")]
        [TestCase("[www.test123.de] - Mad Series - Volume 1 [Retail.HD]", "Mad Series")]
        [TestCase("www.test-hyphen.de - Mad Series - Volume 1 [Retail.FHD]", "Mad Series")]
        [TestCase("[test-hyphen123.co.za] - The Daily Series - 2023-05-26", "The Daily Series")]
        [TestCase("www.test123.co.za - The Series Bros. (2006) - v01.Ch.001", "The Series Bros. (2006)")]
        [TestCase("[www.test-hyphen.ca] - Series (2011) V01", "Series (2011)")]
        [TestCase("test123.ca - Series Time V02 Scan HIGH CRON", "Series Time")]
        [TestCase("[www.test-hyphen123.co.za] - Series Title v01.Ch.001", "Series Title")]
        [TestCase("(mangaawake.com) Series Super - 57 [Scan.HD] [English Subbed]", "Series Super")]

        public void should_not_parse_url_in_name(string postTitle, string title)
        {
            var result = Parser.Parser.ParseSeriesName(postTitle).CleanSeriesTitle();
            result.Should().Be(title.CleanSeriesTitle());
        }

        [TestCase("Series.2009.v01.Ch.014.English.Scan.HD-LOL[www.abb.com]", "LOL")]
        [TestCase("Series 2009 v01.Ch.014 English Scan HD LOL[www.academy.org]", null)]
        [TestCase("Series Now V05 EXTRAS Retail SD RUNNER[www.aetna.net]", null)]
        [TestCase("Series.Title.V01.EXTRAS.Retail.SD-RUNNER[www.alfaromeo.io]", "RUNNER")]
        [TestCase("2020.Series.2011.12.02.Digital.SD-C4TV[rarbg.to]", "C4TV")]
        [TestCase("Series.Title.v01.Ch.014.English.Scan.HD-LOL[www.abbott.gov]", "LOL")]
        [TestCase("Series 2020 v01.Ch.014 English Scan HD LOL[www.actor.org]", null)]
        [TestCase("Series Live V05 EXTRAS Retail SD RUNNER[www.agency.net]", null)]
        [TestCase("Series.Title.V02.EXTRAS.Retail.SD-RUNNER[www.airbus.io]", "RUNNER")]
        [TestCase("2021.Series.2012.12.02.Digital.SD-C4TV[rarbg.to]", "C4TV")]
        [TestCase("Series.2020.v01.Ch.014.English.Scan.HD-LOL[www.afl.com]", "LOL")]
        [TestCase("Series 2021 v01.Ch.014 English Scan HD LOL[www.adult.org]", null)]
        [TestCase("Series Future V05 EXTRAS Retail SD RUNNER[www.allstate.net]", null)]
        [TestCase("Series.Title.V03.EXTRAS.Retail.SD-RUNNER[www.ally.io]", "RUNNER")]
        [TestCase("2022.Series.2013.12.02.Digital.SD-C4TV[rarbg.to]", "C4TV")]

        public void should_not_parse_url_in_group(string title, string expected)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().Be(expected);
        }
    }
}
