using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Test.Qualities
{
    [TestFixture]
    public class QualityFinderFixture
    {
        [TestCase(QualitySource.Scan, 480, 800)]
        [TestCase(QualitySource.Unknown, 480, 800)]
        public void should_return_ScanSD(QualitySource source, int height, int width)
        {
            // Test height-based logic
            var heightTier = Quality.GetTierFromHeight(height);
            QualityFinder.FindBySourceAndResolution(source, heightTier).Should().Be(Quality.ScanSD);

            // Test width-based logic
            var widthTier = Quality.GetTierFromWidth(width);
            QualityFinder.FindBySourceAndResolution(source, widthTier).Should().Be(Quality.ScanSD);
        }

        [TestCase(QualitySource.Scan, 720, 1280)]
        [TestCase(QualitySource.Unknown, 720, 1280)]
        public void should_return_ScanHD(QualitySource source, int height, int width)
        {
            // Test height-based logic
            var heightTier = Quality.GetTierFromHeight(height);
            QualityFinder.FindBySourceAndResolution(source, heightTier).Should().Be(Quality.ScanHD);

            // Test width-based logic
            var widthTier = Quality.GetTierFromWidth(width);
            QualityFinder.FindBySourceAndResolution(source, widthTier).Should().Be(Quality.ScanHD);
        }

        [TestCase(QualitySource.Scan, 1080, 1920)]
        [TestCase(QualitySource.Unknown, 1080, 1920)]
        public void should_return_ScanFHD(QualitySource source, int height, int width)
        {
            // Test height-based logic
            var heightTier = Quality.GetTierFromHeight(height);
            QualityFinder.FindBySourceAndResolution(source, heightTier).Should().Be(Quality.ScanFHD);

            // Test width-based logic
            var widthTier = Quality.GetTierFromWidth(width);
            QualityFinder.FindBySourceAndResolution(source, widthTier).Should().Be(Quality.ScanFHD);
        }

        [TestCase(QualitySource.Scan, 2160, 3840)]
        [TestCase(QualitySource.WebRip, 2160, 3840)]
        public void should_return_ScanUHD(QualitySource source, int height, int width)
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
