using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class HashedReleaseFixture : CoreTest
    {
        public static object[] HashedReleaseParserCases =
        {
            new object[]
            {
                @"C:\Test\Series.Title.v01.Ch.031.Retail.HD-danke-Empire\0e895c37245186812cb08aab1529cf8ee389dd05.cbz".AsOsAgnostic(),
                "Series Title",
                Quality.RetailMQ,
                "danke-Empire"
            },
            new object[]
            {
                @"C:\Test\0e895c37245186812cb08aab1529cf8ee389dd05\Series.Title.v01.Ch.031.Retail.HD-danke-Empire.cbz".AsOsAgnostic(),
                "Series Title",
                Quality.RetailMQ,
                "danke-Empire"
            },
            new object[]
            {
                @"C:\Test\Fake.Dir.V01C01-Test\eripmE-eknad-DH.liateR.130.hC.10v.eltiT.seireS.cbz".AsOsAgnostic(),
                "Series Title",
                Quality.RetailMQ,
                "danke-Empire"
            },
            new object[]
            {
                @"C:\Test\Fake.Dir.V01C01-Test\aliuqA-DHF.liateR 130.hC 10v eltiT seireS.cbz".AsOsAgnostic(),
                "Series Title",
                Quality.RetailHQ,
                "Aquila"
            },
            new object[]
            {
                @"C:\Test\Series.Title.v01.Ch.001.Retail.SD-1r0n\AHFMZXGHEWD660.cbz".AsOsAgnostic(),
                "Series Title",
                Quality.RetailLQ,
                "1r0n"
            },
            new object[]
            {
                @"C:\Test\Series Title v02 Ch.012 Hybrid FHD-Rillant\Backup_72023.cbz".AsOsAgnostic(),
                "Series Title",
                Quality.HybridHQ,
                "Rillant"
            },
            new object[]
            {
                @"C:\Test\Series Title v04 Ch.008 Retail HD-ECI\123.cbz".AsOsAgnostic(),
                "Series Title",
                Quality.RetailMQ,
                "ECI"
            },
            new object[]
            {
                @"C:\Test\Series Title v04 Ch.008 Retail HD-ECI\abc.cbz".AsOsAgnostic(),
                "Series Title",
                Quality.RetailMQ,
                "ECI"
            },
            new object[]
            {
                @"C:\Test\Series Title v04 Ch.008 Retail HD-ECI\b00bs.cbz".AsOsAgnostic(),
                "Series Title",
                Quality.RetailMQ,
                "ECI"
            },
            new object[]
            {
                @"C:\Test\Series.Title.v02.Ch.023.Scan.HD-NZBgeek/cgajsofuejsa501.cbz".AsOsAgnostic(),
                "Series Title",
                Quality.ScanMQ,
                "NZBgeek"
            },
            new object[]
            {
                @"C:\Test\Series.Title.v04.Ch.003.Retail.FHD-RARBG\170424_26.cbz".AsOsAgnostic(),
                "Series Title",
                Quality.RetailHQ,
                "RARBG"
            },
            new object[]
            {
                @"C:\Test\XxQVHK4GJMP3n2dLpmhW\XxQVHK4GJMP3n2dLpmhW\DH.nacS.010.hC.70v.eltiT.seireS.cbz".AsOsAgnostic(),
                "Series Title",
                Quality.ScanMQ,
                null
            },
            new object[]
            {
                @"DH.nacS.500.hC.50v.eltiT.seireS.cbz".AsOsAgnostic(),
                "Series Title",
                Quality.ScanMQ,
                null
            },
            new object[]
            {
                @"C:\Test\XxQVHK4GJMP3n2dLpmhW\XxQVHK4GJMP3n2dLpmhW\DH.nacS.500.hC.50v.eltiT.seireS.cbz".AsOsAgnostic(),
                "Series Title",
                Quality.ScanMQ,
                null
            },
            new object[]
            {
                @"C:\Test\Series.Title.v02.Ch.024.Scan.HD\abc.xyz.af6021c37f7852.cbz".AsOsAgnostic(),
                "Series Title",
                Quality.ScanMQ,
                null
            },
            new object[]
            {
                @"C:\Test\manga\Series.Title.v04.Ch.003.Retail.FHD-NTb\cwnOJYks5E2WP7zGuzPkdkRK3JkWw0.cbz".AsOsAgnostic(),
                "Series Title",
                Quality.RetailHQ,
                "NTb"
            },
            new object[]
            {
                @"C:\Test\manga\Series.Title.2024.v04.Ch.007.Retail.FHD-NTb/s2e2fYzx5xJhuBjHn5ZXE07Ebi.cbz".AsOsAgnostic(),
                "Series Title 2024",
                Quality.RetailHQ,
                "NTb"
            },
            new object[]
            {
                @"C:\Test\manga\Series.Title.v04.Ch.003.Retail.FHD-NTb\zM0vnVU1SoV4uwTihfzTHkYmJPBemgN3MqXG1fY.cbz".AsOsAgnostic(),
                "Series Title",
                Quality.RetailHQ,
                "NTb"
            },
            new object[]
            {
                @"C:\Test\manga\Series.Title.2023.v02.Ch.002.Retail.FHD-NTb/46XuzmawYQeUBwNdH2Hw2996.cbz".AsOsAgnostic(),
                "Series Title 2023",
                Quality.RetailHQ,
                "NTb"
            },
            new object[]
            {
                @"C:\Test\Fake.Dir.V01C01-Test\DH.nacS.20.hC.agnam.cbz".AsOsAgnostic(),
                "manga",
                Quality.ScanMQ,
                null
            },
        };

        [Test]
        [TestCaseSource(nameof(HashedReleaseParserCases))]
        public void should_properly_parse_hashed_releases(string path, string title, Quality quality, string releaseGroup)
        {
            var result = Parser.Parser.ParsePath(path);
            result.SeriesTitle.Should().Be(title);
            result.Quality.Quality.Should().Be(quality);
            result.ReleaseGroup.Should().Be(releaseGroup);
        }
    }
}
