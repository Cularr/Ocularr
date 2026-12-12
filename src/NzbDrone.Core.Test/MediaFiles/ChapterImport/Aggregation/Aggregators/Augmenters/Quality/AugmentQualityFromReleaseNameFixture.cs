using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.History;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators.Augmenters.Quality;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Aggregation.Aggregators.Augmenters.Quality
{
    [TestFixture]
    public class AugmentQualityFromReleaseNameFixture : CoreTest<AugmentQualityFromReleaseName>
    {
        private LocalWork _localWork;
        private DownloadClientItem _downloadClientItem;
        private ParsedWorkInfo _hdtvParsedWorkInfo;
        private ParsedWorkInfo _webdlParsedWorkInfo;

        [SetUp]
        public void Setup()
        {
            _hdtvParsedWorkInfo = Builder<ParsedWorkInfo>.CreateNew()
                                                         .With(p => p.Quality =
                                                             new QualityModel(Core.Qualities.Quality.ScanMQ))
                                                         .Build();

            _webdlParsedWorkInfo = Builder<ParsedWorkInfo>.CreateNew()
                                                                .With(p => p.Quality =
                                                                    new QualityModel(Core.Qualities.Quality.RetailMQ))
                                                                .Build();

            _localWork = Builder<LocalWork>.CreateNew()
                                           .Build();

            _downloadClientItem = Builder<DownloadClientItem>.CreateNew()
                                                             .Build();
        }

        [Test]
        public void should_return_null_if_download_client_item_is_null()
        {
            Subject.AugmentQuality(_localWork, null).Should().BeNull();
        }

        [Test]
        public void should_return_null_if_no_grabbed_history()
        {
            Mocker.GetMock<IDownloadHistoryService>()
                  .Setup(s => s.GetLatestGrab(It.IsAny<string>()))
                  .Returns((DownloadHistory)null);

            Subject.AugmentQuality(_localWork, _downloadClientItem).Should().BeNull();
        }

        [TestCase("Series.Title.V01.1080p.Digital", QualitySource.Digital, Confidence.Tag, ResolutionTier.MQ, Confidence.Tag)]
        [TestCase("Series.Title.V01.1080p.Scan", QualitySource.Scan, Confidence.Tag, ResolutionTier.MQ, Confidence.Tag)]
        [TestCase("Series.Title.V01.Retail.HD", QualitySource.Retail, Confidence.Tag, ResolutionTier.MQ, Confidence.Tag)]
        [TestCase("Series.Title.V01.Retail.HQ", QualitySource.Retail, Confidence.Tag, ResolutionTier.HQ, Confidence.Tag)]
        [TestCase("Series.Title.V01.SD", QualitySource.WebRip, Confidence.Fallback, ResolutionTier.LQ, Confidence.Tag)]
        [TestCase("Series.Title.V01.Digital", QualitySource.Digital, Confidence.Tag, ResolutionTier.LQ, Confidence.Fallback)]
        [TestCase("Vector Title v01 (2026) (Digital)", QualitySource.Digital, Confidence.Tag, ResolutionTier.LQ, Confidence.Fallback)]
        public void should_return_augmented_quality(string title, QualitySource source, Confidence sourceConfidence, ResolutionTier resolution, Confidence resolutionConfidence)
        {
            Mocker.GetMock<IDownloadHistoryService>()
                  .Setup(s => s.GetLatestGrab(It.IsAny<string>()))
                  .Returns(Builder<DownloadHistory>.CreateNew()
                                                   .With(h => h.SourceTitle = title)
                                                   .Build());

            var result = Subject.AugmentQuality(_localWork, _downloadClientItem);

            result.Should().NotBe(null);
            result.Source.Should().Be(source);
            result.SourceConfidence.Should().Be(sourceConfidence);
            result.Resolution.Should().Be(resolution);
            result.ResolutionConfidence.Should().Be(resolutionConfidence);
        }
    }
}
