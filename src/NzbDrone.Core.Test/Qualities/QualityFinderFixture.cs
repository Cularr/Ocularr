using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Test.Qualities
{

    /// <summary>
    /// Should test against height and widt!
    /// </summary>
    [TestFixture]
    public class QualityFinderFixture
    {
        [TestCase(QualitySource.Scan, 480)]
        [TestCase(QualitySource.Unknown, 480)]
        public void should_return_ScanSD(QualitySource source, int resolution)
        {
            QualityFinder.FindBySourceAndResolution(source, ResolutionTier.SD).Should().Be(Quality.ScanSD);
        }

        [TestCase(QualitySource.Scan, 720)]
        [TestCase(QualitySource.Unknown, 720)]
        public void should_return_ScanHD(QualitySource source, int resolution)
        {
            QualityFinder.FindBySourceAndResolution(source, ResolutionTier.HD).Should().Be(Quality.ScanHD);
        }

        [TestCase(QualitySource.Scan, 1080)]
        [TestCase(QualitySource.Unknown, 1080)]
        public void should_return_ScanFHD(QualitySource source, int resolution)
        {
            QualityFinder.FindBySourceAndResolution(source, ResolutionTier.FHD).Should().Be(Quality.ScanFHD);
        }

        [TestCase(QualitySource.Scan, 2160)]
        [TestCase(QualitySource.WebRip, 2160)]
        public void should_return_ScanUHD(QualitySource source, int resolution)
        {
            QualityFinder.FindBySourceAndResolution(source, ResolutionTier.UHD).Should().Be(Quality.ScanUHD);
        }
    }
}
