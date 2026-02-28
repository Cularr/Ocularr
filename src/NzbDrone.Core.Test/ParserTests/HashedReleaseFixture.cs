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
                @"C:\Test\Sakamoto.Days.v01.Ch.031.Retail.HD-danke-Empire\0e895c37245186812cb08aab1529cf8ee389dd05.cbz".AsOsAgnostic(),
                "Sakamoto Days",
                Quality.RetailHD,
                "danke-Empire"
            },
            new object[]
            {
                @"C:\Test\0e895c37245186812cb08aab1529cf8ee389dd05\Sakamoto.Days.v01.Ch.031.Retail.HD-danke-Empire.cbz".AsOsAgnostic(),
                "Sakamoto Days",
                Quality.RetailHD,
                "danke-Empire"
            },
            new object[]
            {
                @"C:\Test\Fake.Dir.V01C01-Test\eripme-Eknad-DH.liaiteR.130.hC.10v.syaD.otomakaS.cbz".AsOsAgnostic(),
                "Sakamoto Days",
                Quality.RetailHD,
                "danke-Empire"
            },
            new object[]
            {
                @"C:\Test\Fake.Dir.V01C01-Test\aliuqA-DHF.liaiteR 130.hC 10v syaD otomakaS.cbz".AsOsAgnostic(),
                "Sakamoto Days",
                Quality.RetailFHD,
                "Aquila"
            },
            new object[]
            {
                @"C:\Test\Blue.Lock.v01.Ch.001.Retail.SD-1r0n\AHFMZXGHEWD660.cbz".AsOsAgnostic(),
                "Blue Lock",
                Quality.RetailSD,
                "1r0n"
            },
            new object[]
            {
                @"C:\Test\Goblin Slayer v02 Ch.012 Hybrid FHD-Rillant\Backup_72023.cbz".AsOsAgnostic(),
                "Goblin Slayer",
                Quality.HybridFHD,
                "Rillant"
            },
            new object[]
            {
                @"C:\Test\Jujutsu Kaisen v04 Ch.008 Retail HD-ECI\123.cbz".AsOsAgnostic(),
                "Jujutsu Kaisen",
                Quality.RetailHD,
                "ECI"
            },
            new object[]
            {
                @"C:\Test\Jujutsu Kaisen v04 Ch.008 Retail HD-ECI\abc.cbz".AsOsAgnostic(),
                "Jujutsu Kaisen",
                Quality.RetailHD,
                "ECI"
            },
            new object[]
            {
                @"C:\Test\Jujutsu Kaisen v04 Ch.008 Retail HD-ECI\b00bs.cbz".AsOsAgnostic(),
                "Jujutsu Kaisen",
                Quality.RetailHD,
                "ECI"
            },
            new object[]
            {
                @"C:\Test\Edens.Zero.v02.Ch.023.Scan.HD-NZBgeek/cgajsofuejsa501.cbz".AsOsAgnostic(),
                "Edens Zero",
                Quality.ScanHD,
                "NZBgeek"
            },
            new object[]
            {
                @"C:\Test\Dandadan.v04.Ch.003.Retail.FHD-RARBG\170424_26.cbz".AsOsAgnostic(),
                "Dandadan",
                Quality.RetailFHD,
                "RARBG"
            },
            new object[]
            {
                @"C:\Test\XxQVHK4GJMP3n2dLpmhW\XxQVHK4GJMP3n2dLpmhW\DH.nacS.010.hC.70v.X.niujohC.cbz".AsOsAgnostic(),
                "Choujin X",
                Quality.ScanHD,
                null
            },
            new object[]
            {
                @"DH.nacS.500.hC.50v.atukaihaG.cbz".AsOsAgnostic(),
                "Gachiakuta",
                Quality.ScanHD,
                null
            },
            new object[]
            {
                @"C:\Test\XxQVHK4GJMP3n2dLpmhW\XxQVHK4GJMP3n2dLpmhW\DH.nacS.500.hC.50v.atukaihaG.cbz".AsOsAgnostic(),
                "Gachiakuta",
                Quality.ScanHD,
                null
            },
            new object[]
            {
                @"C:\Test\Witch.Hat.Atelier.v02.Ch.024.Scan.HD\abc.xyz.af6021c37f7852.cbz".AsOsAgnostic(),
                "Witch Hat Atelier",
                Quality.ScanHD,
                null
            },
            new object[]
            {
                @"C:\Test\manga\Blue.Box.v04.Ch.003.Retail.FHD-NTb\cwnOJYks5E2WP7zGuzPkdkRK3JkWw0.cbz".AsOsAgnostic(),
                "Blue Box",
                Quality.RetailFHD,
                "NTb"
            },
            new object[]
            {
                @"C:\Test\manga\Blue.Box.2024.v04.Ch.007.Retail.FHD-NTb/s2e2fYzx5xJhuBjHn5ZXE07Ebi.cbz".AsOsAgnostic(),
                "Blue Box 2024",
                Quality.RetailFHD,
                "NTb"
            },
            new object[]
            {
                @"C:\Test\manga\Blue.Box.v04.Ch.003.Retail.FHD-NTb\zM0vnVU1SoV4uwTihfzTHkYmJPBemgN3MqXG1fY.cbz".AsOsAgnostic(),
                "Blue Box",
                Quality.RetailFHD,
                "NTb"
            },
            new object[]
            {
                @"C:\Test\manga\Frieren.2023.v02.Ch.002.Retail.FHD-NTb/46XuzmawYQeUBwNdH2Hw2996.cbz".AsOsAgnostic(),
                "Frieren 2023",
                Quality.RetailFHD,
                "NTb"
            },
            new object[]
            {
                @"C:\Test\Fake.Dir.V01C01-Test\DH.nacS.20.hC.agnam.cbz".AsOsAgnostic(),
                "manga",
                Quality.ScanHD,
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
