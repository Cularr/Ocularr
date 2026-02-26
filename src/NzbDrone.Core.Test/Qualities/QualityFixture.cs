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
    {                 /// <summary>
                      /// needs  new mapping and deduplication and addions 
                      /// </summary>
        public static object[] FromIntCases =
                {
                        new object[] { 0, Quality.Unknown },
                        new object[] { 1, Quality.ScanSD },
                        new object[] { 2, Quality.RetailSD },
                        new object[] { 3, Quality.RetailFHD },
                        new object[] { 4, Quality.ScanHD },
                        new object[] { 5, Quality.RetailHD },
                        new object[] { 6, Quality.HybridHD },
                        new object[] { 7, Quality.HybridFHD },
                        new object[] { 8, Quality.RetailSD },
                        new object[] { 9, Quality.ScanFHD },
                        new object[] { 10, Quality.ScanFHD },
                        new object[] { 16, Quality.ScanUHD },
                        new object[] { 18, Quality.RetailUHD },
                        new object[] { 19, Quality.HybridUHD },
                };
        /// <summary>
        /// needs  new mapping and deduplication and addition s
        /// </summary>
        public static object[] ToIntCases =
                {
                        new object[] { Quality.Unknown, 0 },
                        new object[] { Quality.ScanSD, 1 },
                        new object[] { Quality.RetailSD, 2 },
                        new object[] { Quality.RetailFHD, 3 },
                        new object[] { Quality.ScanHD, 4 },
                        new object[] { Quality.RetailHD, 5 },
                        new object[] { Quality.HybridHD, 6 },
                        new object[] { Quality.HybridFHD, 7 },
                        new object[] { Quality.RetailSD, 8 },
                        new object[] { Quality.ScanFHD, 9 },
                        new object[] { Quality.ScanFHD, 10 },
                        new object[] { Quality.ScanUHD, 16 },
                        new object[] { Quality.RetailUHD, 18 },
                        new object[] { Quality.HybridUHD, 19 },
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
            /// <summary>
            /// needs  new mapping and deduplication and addions 
            /// </summary>
            var qualities = new List<Quality>
            {
                Quality.Unknown,
                Quality.ScanSD,
                Quality.RetailSD,
                Quality.RetailSD,
                Quality.ScanHD,
                Quality.ScanFHD,
                Quality.ScanUHD,
                Quality.ScanFHD,
                Quality.RetailHD,
                Quality.RetailFHD,
                Quality.RetailUHD,
                Quality.HybridHD,
                Quality.HybridFHD,
                Quality.HybridUHD,
            };

            if (allowed.Length == 0)
            {
                allowed = qualities.ToArray();
            }

            var items = qualities
                .Except(allowed)
                .Concat(allowed)
                .Select(v => new QualityProfileQualityItem { Quality = v, Allowed = allowed.Contains(v) }).ToList();

            return items;
        }
    }
}
