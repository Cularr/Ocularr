using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicFileInfoReaderRefreshFixture : CoreTest<ComicFileInfoReader>
    {
        private const string ArchivePath = "/media/manga/chapter.cbz";

        private ComicMediaInfoModel _previous;

        [SetUp]
        public void Setup()
        {
            Mocker.GivenComicInfoReaders();

            Mocker.GetMock<IDiskProvider>().Setup(d => d.FileExists(ArchivePath)).Returns(true);

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns(new List<string> { "001.jpg", "002.jpg", "003.jpg" });

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "Fresh" } });

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ReadEntries(ArchivePath, It.IsAny<IReadOnlyCollection<string>>()))
                .Returns(new List<ComicArchiveData>());

            _previous = new ComicMediaInfoModel
            {
                SchemaRevision = ComicFileInfoReader.CURRENT_COMIC_INFO_SCHEMA_REVISION,
                Series = "Stale",
                PageCount = 3,
                ImageFormat = "JPEG",
                ImageWidth = 1200,
                ImageHeight = 1800,
                ColorProfile = ComicColorProfile.Grayscale,
                IsWebtoon = false
            };
        }

        [Test]
        public void should_refresh_tags_without_sampling_pages_again()
        {
            var result = Subject.RefreshComicInfo(ArchivePath, _previous);

            result.Series.Should().Be("Fresh");
            result.PageCount.Should().Be(3);
            result.ImageWidth.Should().Be(1200);
            result.ImageHeight.Should().Be(1800);
            result.ImageFormat.Should().Be("JPEG");
            result.ColorProfile.Should().Be(ComicColorProfile.Grayscale);
            Mocker.GetMock<IComicArchiveService>().Verify(v => v.ReadEntries(ArchivePath, It.IsAny<IReadOnlyCollection<string>>()), Times.Never());
        }

        [Test]
        public void should_sample_pages_when_page_count_changed()
        {
            _previous.PageCount = 2;

            Subject.RefreshComicInfo(ArchivePath, _previous);

            Mocker.GetMock<IComicArchiveService>().Verify(v => v.ReadEntries(ArchivePath, It.IsAny<IReadOnlyCollection<string>>()), Times.Once());
        }
    }
}
