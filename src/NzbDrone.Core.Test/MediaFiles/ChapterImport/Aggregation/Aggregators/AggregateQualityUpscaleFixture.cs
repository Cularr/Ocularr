using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators.Augmenters.Quality;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    [TestFixture]
    public class AggregateQualityUpscaleFixture : CoreTest<AggregateQuality>
    {
        [SetUp]
        public void Setup()
        {
            var augmenter = new Mock<IAugmentQuality>();
            augmenter.Setup(s => s.AugmentQuality(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                     .Returns(new AugmentQualityResult(QualitySource.Digital, Confidence.Tag, ResolutionTier.HQ, Confidence.MediaInfo, new Revision(), Confidence.Default));

            Mocker.SetConstant<IEnumerable<IAugmentQuality>>(new[] { augmenter.Object }.ToList());
        }

        [Test]
        public void should_keep_official_source_when_not_upscaled()
        {
            Subject.Aggregate(new LocalWork { Path = "/downloads/Series Title v07.cbz" }, null).Quality.Quality.Should().Be(Quality.DigitalHQ);
        }

        [Test]
        public void should_remap_official_source_when_media_info_is_upscaled()
        {
            var localWork = new LocalWork { Path = "/downloads/Series Title v07.cbz", MediaInfo = new ComicMediaInfoModel { IsUpscaled = true } };

            Subject.Aggregate(localWork, null).Quality.Quality.Should().Be(Quality.WebRipHQ);
        }

        [Test]
        public void should_remap_official_source_when_file_name_is_upscaled()
        {
            Subject.Aggregate(new LocalWork { Path = "/downloads/Series Title v07 [waifu2x].cbz" }, null).Quality.Quality.Should().Be(Quality.WebRipHQ);
        }

        [TestCase(QualitySource.Master, ResolutionTier.HQ, "WebRipHQ")]
        [TestCase(QualitySource.Digital, ResolutionTier.ELQ, "WebRipELQ")]
        [TestCase(QualitySource.Hybrid, ResolutionTier.ELQ, "WebRipELQ")]
        [TestCase(QualitySource.Digital, ResolutionTier.UHQ, "ScanUHQ")]
        public void should_remap_measured_source_and_tier_before_resolving(QualitySource source, ResolutionTier tier, string expected)
        {
            var augmenter = new Mock<IAugmentQuality>();
            augmenter.Setup(s => s.AugmentQuality(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                     .Returns(new AugmentQualityResult(source, Confidence.Tag, tier, Confidence.MediaInfo, new Revision(), Confidence.Default));

            Mocker.SetConstant<IEnumerable<IAugmentQuality>>(new[] { augmenter.Object }.ToList());

            var localWork = new LocalWork { Path = "/downloads/Series Title v07.cbz", MediaInfo = new ComicMediaInfoModel { IsUpscaled = true } };

            Subject.Aggregate(localWork, null).Quality.Quality.Name.Replace(" ", string.Empty).Should().Be(expected);
        }

        [Test]
        public void should_remap_with_measured_tier_using_real_augmenters()
        {
            Mocker.SetConstant<IEnumerable<IAugmentQuality>>(new IAugmentQuality[]
            {
                Mocker.Resolve<AugmentQualityFromFileName>(),
                Mocker.Resolve<AugmentQualityFromMediaInfo>()
            }.ToList());

            const string fileName = "Series Title v07 Digital UHQ Upscaled.cbz";
            var localWork = new LocalWork
            {
                Path = "/downloads/" + fileName,
                FileChapterInfo = Parser.Parser.ParseTitle(fileName),
                MediaInfo = new ComicMediaInfoModel { ImageWidth = 1600, ImageHeight = 2400 }
            };

            var quality = Subject.Aggregate(localWork, null).Quality.Quality;

            quality.Source.Should().Be(QualitySource.WebRip);
            quality.Tier.Should().Be(ComicPageLayout.GetTier(2400, 1600, false));
        }

        [Test]
        public void should_remap_official_source_when_unparsed_folder_name_is_upscaled()
        {
            Subject.Aggregate(new LocalWork { Path = "/downloads/Series Title (Upscaled)/Series Title v01 Digital.cbz" }, null).Quality.Quality.Should().Be(Quality.WebRipHQ);
        }

        [Test]
        public void should_remap_unpacked_file_when_download_title_is_upscaled()
        {
            var localWork = new LocalWork
            {
                Path = "/downloads/Series Title (Upscaled)/ocularr_unpack/0f1e/Series Title v01 Digital.cbz",
                DownloadItem = new DownloadClientItem { Title = "Series Title (Upscaled)" }
            };

            Subject.Aggregate(localWork, null).Quality.Quality.Should().Be(Quality.WebRipHQ);
        }

        [Test]
        public void should_remap_official_source_when_release_name_is_upscaled()
        {
            var localWork = new LocalWork { Path = "/downloads/Series Title v07.cbz", SceneName = "Series Title v07 (Digital) (Upscaled)" };

            Subject.Aggregate(localWork, null).Quality.Quality.Should().Be(Quality.WebRipHQ);
        }
    }
}
