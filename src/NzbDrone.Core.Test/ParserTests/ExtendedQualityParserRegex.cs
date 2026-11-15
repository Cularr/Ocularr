using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class ExtendedQualityParserRegex : CoreTest
    {
        [TestCase("Series.Title.v04.Ch.005.ScanSD-LOL", 0)]
        [TestCase("Series.Title.v04.Ch.005.Garnets.or.Gold.REAL.REAL.PROPER.ScanSD-W4F", 2)]
        [TestCase("Series.Title.v03.Ch.017.REAL.PROPER.ScanHD-ORENJI-RP", 1)]
        [TestCase("Series.Title.v05.Ch.009.REAL.PROPER.ScanSD-KILLERS", 1)]
        [TestCase("Series.Title.v14.Ch.001.REAL.PROPER.ScanHD-KILLERS", 1)]
        [TestCase("Series.Title.v02.Ch.006.real.proper.ScanHD.Digital-2hd", 0)]
        [TestCase("Series.Title.v21.Ch.007.Super.Duper.Real.Proper.ScanSD-FTP", 0)]
        [TestCase("Series.Title.v21.Ch.007.PROPER.ScanSD-RiVER-RP", 0)]
        [TestCase("Series.Title.v07.Ch.011.PROPER.REAL.RERIP.ScanFHD.Retail-TENEIGHTY", 1)]
        [TestCase("[MGS] - Series Title - Chapter 02v2 - [D8B6C90D]", 0)]
        [TestCase("[Hatsuyuki] Series Title - 07 [v2][848x480][23D8F455].cbr", 0)]
        [TestCase("[DeadFish] Series Title - 01v3 [ScanHD]", 0)]
        [TestCase("[DeadFish] Series Title - 01v4 [ScanHD]", 0)]
        [TestCase("The Real Housewives of Series Place - v01.Ch.001 - Why are we doing this?", 0)]
        public void should_parse_reality_from_title(string title, int reality)
        {
            QualityParser.ParseQuality(title).Revision.Real.Should().Be(reality);
        }

        [TestCase("Series.Title.v04.Ch.005.ScanSD-LOL", 1)]
        [TestCase("Series.Title.v04.Ch.005.Garnets.or.Gold.REAL.REAL.PROPER.ScanSD-W4F", 2)]
        [TestCase("Series.Title.v03.Ch.017.REAL.PROPER.ScanHD-ORENJI-RP", 2)]
        [TestCase("Series.Title.v05.Ch.009.REAL.PROPER.ScanSD-KILLERS", 2)]
        [TestCase("Series.Title.v14.Ch.001.REAL.PROPER.ScanHD-KILLERS", 2)]
        [TestCase("Series.Title.v02.Ch.006.real.proper.ScanHD.Digital-2hd", 2)]
        [TestCase("Series.Title.v21.Ch.007.Super.Duper.Real.Proper.ScanSD-FTP", 2)]
        [TestCase("Series.Title.v21.Ch.007.PROPER.ScanSD-RiVER-RP", 2)]
        [TestCase("Series.Title.v07.Ch.011.PROPER.REAL.RERIP.ScanFHD.Retail-TENEIGHTY", 2)]
        [TestCase("[MGS] - Series Title - Chapter 02v2 - [D8B6C90D]", 2)]
        [TestCase("[Hatsuyuki] Series Title - 07 [v2][848x480][23D8F455].cbr", 2)]
        [TestCase("[DeadFish] Series Title - 01v3 [ScanHD]", 3)]
        [TestCase("[DeadFish] Series Title - 01v4 [ScanHD]", 4)]
        [TestCase("[Vivid-Asenshi] Series Title - 04v2 [266EE983]", 2)]
        [TestCase("[Vivid-Asenshi] Series Title - 03v2 [66A05817]", 2)]
        [TestCase("[Vivid-Asenshi] Series Title - 02v2 [1F67AB55]", 2)]
        [TestCase("[Hatsuyuki] Series Title - 07 [v999999999999].cbr", 1)]
        [TestCase("Series Title - 07 version 999999999999.cbr", 1)]
        public void should_parse_version_from_title(string title, int version)
        {
            QualityParser.ParseQuality(title).Revision.Version.Should().Be(version);
        }
    }
}
