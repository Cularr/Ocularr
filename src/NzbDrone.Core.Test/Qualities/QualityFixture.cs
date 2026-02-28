using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Qualities
{
    [TestFixture]
    public class QualityFixture : CoreTest
    {
        public static object[] FromIntCases =
        {
            new object[] { 0, Quality.Unknown },
            new object[] { 1, Quality.WebRipCAM },
            new object[] { 2, Quality.WebRipSD },
            new object[] { 3, Quality.WebRipHD },
            new object[] { 4, Quality.WebRipFHD },
            new object[] { 10, Quality.ScanCAM },
            new object[] { 11, Quality.ScanSD },
            new object[] { 12, Quality.ScanHD },
            new object[] { 13, Quality.ScanFHD },
            new object[] { 14, Quality.ScanUHD },
            new object[] { 30, Quality.RetailSD },
            new object[] { 31, Quality.RetailHD },
            new object[] { 32, Quality.RetailFHD },
            new object[] { 33, Quality.RetailUHD },
            new object[] { 35, Quality.HybridSD },
            new object[] { 36, Quality.HybridHD },
            new object[] { 37, Quality.HybridFHD },
            new object[] { 38, Quality.HybridUHD },
            new object[] { 40, Quality.DigitalSD },
            new object[] { 41, Quality.DigitalHD },
            new object[] { 42, Quality.DigitalFHD },
            new object[] { 43, Quality.DigitalUHD },
            new object[] { 44, Quality.DigitalVector },
            new object[] { 90, Quality.Master },
            new object[] { 91, Quality.MasterVector }
        };

        public static object[] ToIntCases =
        {
            new object[] { Quality.Unknown, 0 },
            new object[] { Quality.WebRipCAM, 1 },
            new object[] { Quality.WebRipSD, 2 },
            new object[] { Quality.WebRipHD, 3 },
            new object[] { Quality.WebRipFHD, 4 },
            new object[] { Quality.ScanCAM, 10 },
            new object[] { Quality.ScanSD, 11 },
            new object[] { Quality.ScanHD, 12 },
            new object[] { Quality.ScanFHD, 13 },
            new object[] { Quality.ScanUHD, 14 },
            new object[] { Quality.RetailSD, 30 },
            new object[] { Quality.RetailHD, 31 },
            new object[] { Quality.RetailFHD, 32 },
            new object[] { Quality.RetailUHD, 33 },
            new object[] { Quality.HybridSD, 35 },
            new object[] { Quality.HybridHD, 36 },
            new object[] { Quality.HybridFHD, 37 },
            new object[] { Quality.HybridUHD, 38 },
            new object[] { Quality.DigitalSD, 40 },
            new object[] { Quality.DigitalHD, 41 },
            new object[] { Quality.DigitalFHD, 42 },
            new object[] { Quality.DigitalUHD, 43 },
            new object[] { Quality.DigitalVector, 44 },
            new object[] { Quality.Master, 90 },
            new object[] { Quality.MasterVector, 91 }
        };

        [Test]
        [TestCaseSource(nameof(FromIntCases))]
        public void should_be_able_to_convert_int_to_qualityTypes(int source, Quality expected)
        {
            var quality = (Quality)source;
            quality.Should().Be(expected);
        }

        [Test]
        [TestCaseSource(nameof(ToIntCases))]
        public void should_be_able_to_convert_qualityTypes_to_int(Quality source, int expected)
        {
            var i = (int)source;
            i.Should().Be(expected);
        }

        public static List<QualityProfileQualityItem> GetDefaultQualities(params Quality[] allowed)
        {
            var qualities = new List<Quality>
            {
                Quality.Unknown,
                Quality.WebRipCAM,
                Quality.WebRipSD,
                Quality.WebRipHD,
                Quality.WebRipFHD,
                Quality.ScanCAM,
                Quality.ScanSD,
                Quality.ScanHD,
                Quality.ScanFHD,
                Quality.ScanUHD,
                Quality.RetailSD,
                Quality.RetailHD,
                Quality.RetailFHD,
                Quality.RetailUHD,
                Quality.HybridSD,
                Quality.HybridHD,
                Quality.HybridFHD,
                Quality.HybridUHD,
                Quality.DigitalSD,
                Quality.DigitalHD,
                Quality.DigitalFHD,
                Quality.DigitalUHD,
                Quality.DigitalVector,
                Quality.Master,
                Quality.MasterVector
            };

            if (allowed.Length == 0)
            {
                allowed = qualities.ToArray();
            }

            var items = qualities
                .Select(v => new QualityProfileQualityItem { Quality = v, Allowed = allowed.Contains(v) })
                .ToList();

            return items;
        }
    }
}
