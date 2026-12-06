using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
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
            Mocker.GivenComicInfoReaders();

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
            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "Series Title", ScanInformation = scanInformation } });

            Subject.GetComicInfo(ArchivePath).TranslationType.Should().Be(expected);
        }

        [TestCase("(MTL) (Upscaled) (c2c)", QualitySource.Unknown)]
        [TestCase("TCB Scans (Fan TL)", QualitySource.Scan)]
        [TestCase("[Upscaled]", QualitySource.Unknown)]
        [TestCase("Fan Translation", QualitySource.Unknown)]
        [TestCase("C2C", QualitySource.Unknown)]
        [TestCase("Upscaled c2c", QualitySource.Unknown)]
        [TestCase("TCB Scans [Upscaled]", QualitySource.Scan)]
        [TestCase("MTL Scans", QualitySource.Scan)]
        [TestCase("(TCB Scans, Upscaled)", QualitySource.Scan)]
        [TestCase("[TCB Scans c2c]", QualitySource.Scan)]
        [TestCase("(Upscaled, c2c)", QualitySource.Unknown)]
        [TestCase("[MTL_Upscaled]", QualitySource.Unknown)]
        [TestCase("[Fan_TL_c2c]", QualitySource.Unknown)]
        public void should_not_take_written_markers_as_scan_source(string scanInformation, QualitySource expected)
        {
            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "Series Title", ScanInformation = scanInformation } });

            Subject.GetComicInfo(ArchivePath).QualitySource.Should().Be(expected);
        }

        [Test]
        public void should_read_translation_type_from_metron_info_notes()
        {
            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = new MetronInfoModel { Notes = "(MTL)" } });

            Subject.GetComicInfo(ArchivePath).TranslationType.Should().Be(TranslationType.Machine);
        }

        [Test]
        public void should_read_translation_type_from_comic_info_when_metron_info_exists()
        {
            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata
                {
                    ComicInfo = new ComicInfoModel { Series = "Series Title", ScanInformation = "Fan TL" },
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

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(folder))
                .Returns(new ComicMetadata
                {
                    ComicInfo = new ComicInfoModel { Series = "Series Title", ScanInformation = "MTL" },
                    MetronInfo = new MetronInfoModel()
                });

            var result = Subject.GetComicInfo(folder);

            result.TranslationType.Should().Be(TranslationType.Machine);
            result.ScanInformation.Should().Be("MTL");
        }
    }
}
