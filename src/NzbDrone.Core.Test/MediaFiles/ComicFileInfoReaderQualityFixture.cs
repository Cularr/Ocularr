using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicFileInfoReaderQualityFixture : ComicFileInfoReaderFixtureBase
    {
        [Test]
        public void should_detect_digital_quality_source()
        {
            var comicInfo = new ComicInfoModel { Series = "Test", Format = "digital" };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Digital);
        }

        [Test]
        public void should_detect_webrip_quality_source()
        {
            var comicInfo = new ComicInfoModel { Series = "Test", Format = "webrip" };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.WebRip);
        }

        [Test]
        public void should_detect_web_quality_source()
        {
            var comicInfo = new ComicInfoModel { Series = "Test", Format = "web" };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.WebRip);
        }

        [Test]
        public void should_detect_retail_quality_source()
        {
            var comicInfo = new ComicInfoModel { Series = "Test", Format = "retail" };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Retail);
        }

        [Test]
        public void should_detect_master_quality_source()
        {
            var comicInfo = new ComicInfoModel { Series = "Test", Format = "master" };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Master);
        }

        [Test]
        public void should_detect_hybrid_quality_source()
        {
            var comicInfo = new ComicInfoModel { Series = "Test", Format = "hybrid" };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Hybrid);
        }

        [Test]
        public void should_detect_scan_quality_source_from_scan_information()
        {
            var comicInfo = new ComicInfoModel { Series = "Test", ScanInformation = "300dpi scan" };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Scan);
        }

        [Test]
        public void should_return_unknown_quality_source_when_no_format_or_scan_info()
        {
            var comicInfo = new ComicInfoModel { Series = "Test" };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Unknown);
        }

        [TestCase(MetronAgeRating.Unknown, null)]
        [TestCase(MetronAgeRating.Everyone, "Everyone")]
        [TestCase(MetronAgeRating.Teen, "Teen")]
        [TestCase(MetronAgeRating.TeenPlus, "Teen Plus")]
        [TestCase(MetronAgeRating.Mature, "Mature 17+")]
        [TestCase(MetronAgeRating.Explicit, "Explicit")]
        [TestCase(MetronAgeRating.Adult, "Adults Only 18+")]
        public void should_format_metron_age_rating(MetronAgeRating rating, string expected)
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test" },
                AgeRating = rating
            };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.ContentRating.Should().Be(expected);
        }

        [Test]
        public void should_detect_quality_source_from_metron_series_format()
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test", Format = MetronSeriesFormat.DigitalChapter }
            };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Digital);
        }

        [TestCase(MetronSeriesFormat.Annual)]
        [TestCase(MetronSeriesFormat.LimitedSeries)]
        [TestCase(MetronSeriesFormat.OneShot)]
        [TestCase(MetronSeriesFormat.SingleIssue)]
        public void should_return_unknown_quality_source_for_non_mapped_metron_formats(string format)
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test", Format = format }
            };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Unknown);
        }

        [Test]
        public void should_detect_quality_source_from_metron_digital_chapter_format()
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test", Format = "Digital Chapter" }
            };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Digital);
        }

        [Test]
        public void should_detect_quality_source_from_metron_graphic_novel_format()
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test", Format = "Graphic Novel" }
            };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Retail);
        }

        [Test]
        public void should_detect_quality_source_from_metron_hardcover_format()
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test", Format = "Hardcover" }
            };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Retail);
        }

        [Test]
        public void should_detect_quality_source_from_metron_omnibus_format()
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test", Format = "Omnibus" }
            };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Retail);
        }

        [Test]
        public void should_detect_quality_source_from_metron_trade_paperback_format()
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test", Format = "Trade Paperback" }
            };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Retail);
        }

        [Test]
        public void should_return_unknown_quality_source_for_unrecognized_metron_format()
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test", Format = "Single Issue" }
            };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Unknown);
        }
    }
}
