using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Test.Qualities
{
    [TestFixture]
    public class QualityFinderFixture
    {
        [TestCase(QualitySource.WebRip, 1000, 700)]
        [TestCase(QualitySource.Unknown, 1000, 700)]
        public void should_return_WebRipLQ(QualitySource source, int height, int width)
        {
            // Test height-based logic
            var heightTier = Quality.GetTierFromHeight(height);
            QualityFinder.FindBySourceAndResolution(source, heightTier).Should().Be(Quality.WebRipLQ);

            // Test width-based logic
            var widthTier = Quality.GetTierFromWidth(width);
            QualityFinder.FindBySourceAndResolution(source, widthTier).Should().Be(Quality.WebRipLQ);
        }

        [TestCase(QualitySource.WebRip, 1600, 1000)]
        [TestCase(QualitySource.Unknown, 1600, 1000)]
        public void should_return_WebRipMD(QualitySource source, int height, int width)
        {
            // Test height-based logic
            var heightTier = Quality.GetTierFromHeight(height);
            QualityFinder.FindBySourceAndResolution(source, heightTier).Should().Be(Quality.WebRipMQ);

            // Test width-based logic
            var widthTier = Quality.GetTierFromWidth(width);
            QualityFinder.FindBySourceAndResolution(source, widthTier).Should().Be(Quality.WebRipMQ);
        }

        [TestCase(QualitySource.WebRip, 2400, 1500)]
        [TestCase(QualitySource.Unknown, 2400, 1500)]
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

        [TestCase(QualitySource.Scan)]
        [TestCase(QualitySource.Unknown)]
        [TestCase(QualitySource.Retail)]
        public void should_return_DigitalVector_for_vector_content(QualitySource source)
        {
            QualityFinder.FindBySourceAndResolution(source, ResolutionTier.Vector).Should().Be(Quality.DigitalVector);
        }

        [Test]
        public void should_return_MasterVector_for_master_vector_content()
        {
            QualityFinder.FindBySourceAndResolution(QualitySource.Master, ResolutionTier.Vector).Should().Be(Quality.MasterVector);
        }
    }
}
