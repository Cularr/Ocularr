using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicFileInfoReaderUpscaleFixture : CoreTest<ComicFileInfoReader>
    {
        private const string ArchivePath = "/media/manga/chapter.cbz";
        private const string FolderPath = "/media/manga/chapter";

        [SetUp]
        public void Setup()
        {
            Mocker.GivenComicInfoReaders();

            Mocker.GetMock<IDiskProvider>().Setup(d => d.FileExists(ArchivePath)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(d => d.FolderExists(ArchivePath)).Returns(false);
            Mocker.GetMock<IDiskProvider>().Setup(d => d.FolderExists(FolderPath)).Returns(true);
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.GetImageEntries(ArchivePath)).Returns([]);
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractMetadata(ArchivePath)).Returns(new ComicMetadata());
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractMetadata(FolderPath)).Returns(new ComicMetadata());
        }

        [TestCase("Upscaled", true)]
        [TestCase("Scanned by X, waifu2x", true)]
        [TestCase("300dpi scan", false)]
        public void should_read_upscale_from_scan_information(string scanInformation, bool expected)
        {
            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "Series Title", ScanInformation = scanInformation } });

            Subject.GetComicInfo(ArchivePath).IsUpscaled.Should().Be(expected);
        }

        [Test]
        public void should_read_upscale_from_metron_info_notes()
        {
            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = new MetronInfoModel { Notes = "Upscaled" } });

            Subject.GetComicInfo(ArchivePath).IsUpscaled.Should().BeTrue();
        }

        [Test]
        public void should_read_upscale_from_one_archive_page_name()
        {
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns(["001.jpg", "002_waifu2x_noise2_scale_x2.png", "003.jpg"]);

            Subject.GetComicInfo(ArchivePath).IsUpscaled.Should().BeTrue();
        }

        [Test]
        public void should_not_mark_plain_archive_pages_as_upscaled()
        {
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns(["001.jpg", "002.jpg"]);

            Subject.GetComicInfo(ArchivePath).IsUpscaled.Should().BeFalse();
        }

        [Test]
        public void should_read_upscale_from_one_folder_page_name()
        {
            Mocker.GetMock<IDiskProvider>()
                .Setup(d => d.GetFiles(FolderPath, true))
                .Returns([FolderPath + "/001.png", FolderPath + "/002(noise_scale)(Level2)(x2.000000).png"]);

            Subject.GetComicInfo(FolderPath).IsUpscaled.Should().BeTrue();
        }
    }
}
