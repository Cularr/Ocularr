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
        public void should_return_WebRipSD(QualitySource source, int height, int width)
        {
            // Test height-based logic
            var heightTier = Quality.GetTierFromHeight(height);
            QualityFinder.FindBySourceAndResolution(source, heightTier).Should().Be(Quality.WebRipSD);

            // Test width-based logic
            var widthTier = Quality.GetTierFromWidth(width);
            QualityFinder.FindBySourceAndResolution(source, widthTier).Should().Be(Quality.WebRipSD);
        }

        [TestCase(QualitySource.WebRip, 1600, 1400)]
        [TestCase(QualitySource.Unknown, 1600, 1400)]
        public void should_return_WebRipHD(QualitySource source, int height, int width)
        {
            // Test height-based logic
            var heightTier = Quality.GetTierFromHeight(height);
            QualityFinder.FindBySourceAndResolution(source, heightTier).Should().Be(Quality.WebRipHD);

            // Test width-based logic
            var widthTier = Quality.GetTierFromWidth(width);
            QualityFinder.FindBySourceAndResolution(source, widthTier).Should().Be(Quality.WebRipHD);
        }

        [TestCase(QualitySource.WebRip, 2400, 2000)]
        [TestCase(QualitySource.Unknown, 2400, 2000)]
        public void should_return_WebRipFHD(QualitySource source, int height, int width)
        {
            // Test height-based logic
            var heightTier = Quality.GetTierFromHeight(height);
            QualityFinder.FindBySourceAndResolution(source, heightTier).Should().Be(Quality.WebRipFHD);

            // Test width-based logic
            var widthTier = Quality.GetTierFromWidth(width);
            QualityFinder.FindBySourceAndResolution(source, widthTier).Should().Be(Quality.WebRipFHD);
        }

        [TestCase(QualitySource.Scan, 4000, 3000)]
        [TestCase(QualitySource.WebRip, 4000, 3000)]
        public void should_return_WebRipUHD(QualitySource source, int height, int width)
        {
            // Test height-based logic
            var heightTier = Quality.GetTierFromHeight(height);
            QualityFinder.FindBySourceAndResolution(source, heightTier).Should().Be(Quality.ScanUHD);

            // Test width-based logic
            var widthTier = Quality.GetTierFromWidth(width);
            QualityFinder.FindBySourceAndResolution(source, widthTier).Should().Be(Quality.ScanUHD);
        }
    }
}
