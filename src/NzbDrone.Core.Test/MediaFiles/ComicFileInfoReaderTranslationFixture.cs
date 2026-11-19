using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicFileInfoReaderTranslationFixture : CoreTest<ComicFileInfoReader>
    {
        private const string ArchivePath = "/media/manga/chapter.cbz";

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IDiskProvider>()
                .Setup(d => d.FileExists(ArchivePath))
                .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                .Setup(d => d.FolderExists(ArchivePath))
                .Returns(false);

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns([]);
        }

        [TestCase("Scanlated by Flame Comics", TranslationType.Fan)]
        [TestCase("Fan TL", TranslationType.Fan)]
        [TestCase("MTL", TranslationType.Machine)]
        [TestCase("300dpi scan", TranslationType.Unknown)]
        [TestCase(null, TranslationType.Unknown)]
        public void should_read_translation_type_from_scan_information(string scanInformation, TranslationType expected)
        {
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "Choujin X", ScanInformation = scanInformation } });

            Subject.GetComicInfo(ArchivePath).TranslationType.Should().Be(expected);
        }

        [Test]
        public void should_read_translation_type_from_comic_info_when_metron_info_exists()
        {
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata
                {
                    ComicInfo = new ComicInfoModel { Series = "Choujin X", ScanInformation = "Fan TL" },
                    MetronInfo = new MetronInfoModel()
                });

            var result = Subject.GetComicInfo(ArchivePath);

            result.TranslationType.Should().Be(TranslationType.Fan);
            result.ScanInformation.Should().Be("Fan TL");
        }

        [Test]
        public void should_read_translation_type_from_folder_comic_info_when_metron_info_exists()
        {
            const string folder = "/media/manga/chapter";

            Mocker.GetMock<IDiskProvider>().Setup(d => d.FolderExists(folder)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(d => d.GetFiles(folder, true)).Returns([]);

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(folder))
                .Returns(new ComicMetadata
                {
                    ComicInfo = new ComicInfoModel { Series = "Choujin X", ScanInformation = "MTL" },
                    MetronInfo = new MetronInfoModel()
                });

            var result = Subject.GetComicInfo(folder);

            result.TranslationType.Should().Be(TranslationType.Machine);
            result.ScanInformation.Should().Be("MTL");
        }
    }
}
