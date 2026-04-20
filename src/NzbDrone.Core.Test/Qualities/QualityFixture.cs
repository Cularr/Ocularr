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
            new object[] { 10, Quality.CamELQ },
            new object[] { 11, Quality.CamLQ },
            new object[] { 12, Quality.CamMQ },
            new object[] { 20, Quality.WebRipELQ },
            new object[] { 21, Quality.WebRipLQ },
            new object[] { 22, Quality.WebRipMQ },
            new object[] { 23, Quality.WebRipHQ },
            new object[] { 30, Quality.ScanELQ },
            new object[] { 31, Quality.ScanLQ },
            new object[] { 32, Quality.ScanMQ },
            new object[] { 33, Quality.ScanHQ },
            new object[] { 34, Quality.ScanUHQ },
            new object[] { 41, Quality.RetailLQ },
            new object[] { 42, Quality.RetailMQ },
            new object[] { 43, Quality.RetailHQ },
            new object[] { 44, Quality.RetailUHQ },
            new object[] { 51, Quality.HybridLQ },
            new object[] { 52, Quality.HybridMQ },
            new object[] { 53, Quality.HybridHQ },
            new object[] { 54, Quality.HybridUHQ },
            new object[] { 61, Quality.DigitalLQ },
            new object[] { 62, Quality.DigitalMQ },
            new object[] { 63, Quality.DigitalHQ },
            new object[] { 64, Quality.DigitalUHQ },
            new object[] { 65, Quality.DigitalVector },
            new object[] { 74, Quality.Master },
            new object[] { 75, Quality.MasterVector }
        };

        public static object[] ToIntCases =
        {
            new object[] { Quality.Unknown, 0 },
            new object[] { Quality.CamELQ, 10 },
            new object[] { Quality.CamLQ, 11 },
            new object[] { Quality.CamMQ, 12 },
            new object[] { Quality.WebRipELQ, 20 },
            new object[] { Quality.WebRipLQ, 21 },
            new object[] { Quality.WebRipMQ, 22 },
            new object[] { Quality.WebRipHQ, 23 },
            new object[] { Quality.ScanELQ, 30 },
            new object[] { Quality.ScanLQ, 31 },
            new object[] { Quality.ScanMQ, 32 },
            new object[] { Quality.ScanHQ, 33 },
            new object[] { Quality.ScanUHQ, 34 },
            new object[] { Quality.RetailLQ, 41 },
            new object[] { Quality.RetailMQ, 42 },
            new object[] { Quality.RetailHQ, 43 },
            new object[] { Quality.RetailUHQ, 44 },
            new object[] { Quality.HybridLQ, 51 },
            new object[] { Quality.HybridMQ, 52 },
            new object[] { Quality.HybridHQ, 53 },
            new object[] { Quality.HybridUHQ, 54 },
            new object[] { Quality.DigitalLQ, 61 },
            new object[] { Quality.DigitalMQ, 62 },
            new object[] { Quality.DigitalHQ, 63 },
            new object[] { Quality.DigitalUHQ, 64 },
            new object[] { Quality.DigitalVector, 65 },
            new object[] { Quality.Master, 74 },
            new object[] { Quality.MasterVector, 75 }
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
            var qualities = Quality.DefaultQualityDefinitions
                .OrderBy(q => q.Weight)
                .Select(q => q.Quality)
                .ToList();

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
