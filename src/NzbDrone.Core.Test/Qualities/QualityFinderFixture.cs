using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Test.Qualities
{
    [TestFixture]
    public class QualityFinderFixture
    {
        [TestCase(QualitySource.WebRip, 1000, 800)]
        [TestCase(QualitySource.Unknown, 1000, 800)]
        public void should_return_WebRipLQ(QualitySource source, int height, int width)
        {
            // Test height-based logic
            var heightTier = Quality.GetTierFromHeight(height);
            QualityFinder.FindBySourceAndResolution(source, heightTier).Should().Be(Quality.WebRipLQ);

            // Test width-based logic
            var widthTier = Quality.GetTierFromWidth(width);
            QualityFinder.FindBySourceAndResolution(source, widthTier).Should().Be(Quality.WebRipLQ);
        }

        [TestCase(QualitySource.WebRip, 1600, 1400)]
        [TestCase(QualitySource.Unknown, 1600, 1400)]
        public void should_return_WebRipMD(QualitySource source, int height, int width)
        {
            // Test height-based logic
            var heightTier = Quality.GetTierFromHeight(height);
            QualityFinder.FindBySourceAndResolution(source, heightTier).Should().Be(Quality.WebRipMQ);

            // Test width-based logic
            var widthTier = Quality.GetTierFromWidth(width);
            QualityFinder.FindBySourceAndResolution(source, widthTier).Should().Be(Quality.WebRipMQ);
        }

        [TestCase(QualitySource.WebRip, 2400, 2000)]
        [TestCase(QualitySource.Unknown, 2400, 2000)]
        public void should_return_WebRipHQ(QualitySource source, int height, int width)
        {
            // Test height-based logic
            var heightTier = Quality.GetTierFromHeight(height);
            QualityFinder.FindBySourceAndResolution(source, heightTier).Should().Be(Quality.WebRipHQ);

            // Test width-based logic
            var widthTier = Quality.GetTierFromWidth(width);
            QualityFinder.FindBySourceAndResolution(source, widthTier).Should().Be(Quality.WebRipHQ);
        }

        [TestCase(QualitySource.Scan, 4000, 3000)]
        [TestCase(QualitySource.WebRip, 4000, 3000)]
        public void should_return_WebRipUHQ(QualitySource source, int height, int width)
        {
            // Test height-based logic
            var heightTier = Quality.GetTierFromHeight(height);
            QualityFinder.FindBySourceAndResolution(source, heightTier).Should().Be(Quality.ScanUHQ);

            // Test width-based logic
            var widthTier = Quality.GetTierFromWidth(width);
            QualityFinder.FindBySourceAndResolution(source, widthTier).Should().Be(Quality.ScanUHQ);
        }
    }
}
