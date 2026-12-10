using System.Collections.Generic;
using System.IO;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Download;
using NzbDrone.Core.Extras.Files;
using NzbDrone.Core.Extras.Metadata;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Extras.Metadata
{
    [TestFixture]
    public class ExistingMetadataImporterFixture : CoreTest<ExistingMetadataImporter>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Path = @"C:\Test\Series Title".AsOsAgnostic() };

            Mocker.GetMock<IExtraFileService<MetadataFile>>()
                  .Setup(s => s.GetFilesBySeries(1))
                  .Returns(new List<MetadataFile>());

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(_series.Path, false))
                  .Returns(new List<string>());
        }

        private void GivenSidecar(string sidecar)
        {
            var consumer = new Mock<IMetadata>();

            consumer.Setup(c => c.FindMetadataFile(_series, sidecar))
                    .Returns(new MetadataFile { SeriesId = 1, Type = MetadataType.ChapterMetadata, RelativePath = Path.GetFileName(sidecar) });

            Mocker.SetConstant<IEnumerable<IMetadata>>(new[] { consumer.Object });
        }

        [Test]
        public void should_link_sidecar_to_archive_with_same_name()
        {
            var sidecar = Path.Combine(_series.Path, "Series Title v08 (English).xml");
            var japaneseFile = new WorkFile { Id = 6, RelativePath = "Series Title v08 (Japanese).cbz", VolumeNumber = 8 };
            var englishFile = new WorkFile { Id = 7, RelativePath = "Series Title v08 (English).cbz", VolumeNumber = 8 };
            var japanese = new Work { Id = 1, Kind = WorkKind.Volume, Number = 8, FileState = WorkFileState.Direct, WorkFiles = new LazyLoaded<List<WorkFile>>(new List<WorkFile> { japaneseFile }) };

            GivenSidecar(sidecar);

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesBySeries(1))
                  .Returns(new List<WorkFile> { japaneseFile, englishFile });

            Mocker.GetMock<IAggregationService>()
                  .Setup(s => s.Augment(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Callback<LocalWork, DownloadClientItem>((l, _) => l.Works = new List<Work> { japanese });

            Subject.ProcessFiles(_series, new List<string> { sidecar }, new List<string>(), null).ToList();

            Mocker.GetMock<IExtraFileService<MetadataFile>>()
                  .Verify(s => s.Upsert(It.Is<List<MetadataFile>>(l => l.Single().WorkFileId == 7)), Times.Once());
        }

        [Test]
        public void should_link_sidecar_with_unparsable_name_to_archive_with_same_name()
        {
            var sidecar = Path.Combine(_series.Path, "Scan.xml");
            var workFile = new WorkFile { Id = 7, RelativePath = "Scan.cbz", VolumeNumber = 8 };

            GivenSidecar(sidecar);

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesBySeries(1))
                  .Returns(new List<WorkFile> { workFile });

            Mocker.GetMock<IAggregationService>()
                  .Setup(s => s.Augment(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Callback<LocalWork, DownloadClientItem>((l, _) => l.Works = new List<Work>());

            Subject.ProcessFiles(_series, new List<string> { sidecar }, new List<string>(), null).ToList();

            Mocker.GetMock<IExtraFileService<MetadataFile>>()
                  .Verify(s => s.Upsert(It.Is<List<MetadataFile>>(l => l.Single().WorkFileId == 7 && l.Single().VolumeNumber == 8)), Times.Once());
        }

        [Test]
        public void should_link_sidecar_of_untracked_archive_to_file_of_its_volume()
        {
            var sidecar = Path.Combine(_series.Path, "Series Title v08 (English).xml");
            var trackedFile = new WorkFile { Id = 6, RelativePath = "Series Title v08 (Japanese).cbz", VolumeNumber = 8 };
            var volume = new Work { Id = 1, Kind = WorkKind.Volume, Number = 8, FileState = WorkFileState.Direct, WorkFiles = new LazyLoaded<List<WorkFile>>(new List<WorkFile> { trackedFile }) };

            GivenSidecar(sidecar);

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesBySeries(1))
                  .Returns(new List<WorkFile> { trackedFile });

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(_series.Path, false))
                  .Returns(new List<string> { Path.Combine(_series.Path, trackedFile.RelativePath), Path.Combine(_series.Path, "Series Title v08 (English).cbz"), sidecar });

            Mocker.GetMock<IAggregationService>()
                  .Setup(s => s.Augment(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Callback<LocalWork, DownloadClientItem>((l, _) => l.Works = new List<Work> { volume });

            Subject.ProcessFiles(_series, new List<string> { sidecar }, new List<string>(), null).ToList();

            Mocker.GetMock<IExtraFileService<MetadataFile>>()
                  .Verify(s => s.Upsert(It.Is<List<MetadataFile>>(l => l.Single().WorkFileId == 6)), Times.Once());
        }
    }
}
