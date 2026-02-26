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
        private LocalChapter _localChapter;
        private DownloadClientItem _downloadClientItem;
        private ParsedChapterInfo _hdtvParsedChapterInfo;
        private ParsedChapterInfo _webdlParsedChapterInfo;

        [SetUp]
        public void Setup()
        {
            _hdtvParsedChapterInfo = Builder<ParsedChapterInfo>.CreateNew()
                                                               .With(p => p.Quality =
                                                                   new QualityModel(Core.Qualities.Quality.ScanHD))
                                                               .Build();

            _webdlParsedChapterInfo = Builder<ParsedChapterInfo>.CreateNew()
                                                                .With(p => p.Quality =
                                                                    new QualityModel(Core.Qualities.Quality.RetailHD))
                                                                .Build();

            _localChapter = Builder<LocalChapter>.CreateNew()
                                                 .Build();

            _downloadClientItem = Builder<DownloadClientItem>.CreateNew()
                                                             .Build();
        }

        [Test]
        public void should_return_null_if_download_client_item_is_null()
        {
            Subject.AugmentQuality(_localChapter, null).Should().BeNull();
        }

        [Test]
        public void should_return_null_if_no_grabbed_history()
        {
            Mocker.GetMock<IDownloadHistoryService>()
                  .Setup(s => s.GetLatestGrab(It.IsAny<string>()))
                  .Returns((DownloadHistory)null);

            Subject.AugmentQuality(_localChapter, _downloadClientItem).Should().BeNull();
        }

        /// <summary>
        /// Chnage test cases 
        /// </summary>
        [TestCase("Series.Title.S01E01.1080p.WEB.x264", QualitySource.WebRip, Confidence.Tag, 1080, Confidence.Tag)]
        [TestCase("Series.Title.S01E01.WEB.x264", QualitySource.WebRip, Confidence.Tag, 480, Confidence.Fallback)]
        [TestCase("Series.Title.S01E01.720p.x264", QualitySource.Scan, Confidence.Fallback, 720, Confidence.Tag)]
        public void should_return_augmented_quality(string title, QualitySource source, Confidence sourceConfidence, int resolution, Confidence resolutionConfidence)
        {
            Mocker.GetMock<IDownloadHistoryService>()
                  .Setup(s => s.GetLatestGrab(It.IsAny<string>()))
                  .Returns(Builder<DownloadHistory>.CreateNew()
                                                   .With(h => h.SourceTitle = title)
                                                   .Build());

            var result = Subject.AugmentQuality(_localChapter, _downloadClientItem);

            result.Should().NotBe(null);
            result.Source.Should().Be(source);
            result.SourceConfidence.Should().Be(sourceConfidence);
            result.Resolution.Should().Be(Core.Qualities.Quality.GetTierFromHeight(resolution));
            result.ResolutionConfidence.Should().Be(resolutionConfidence);
        }
    }
}
