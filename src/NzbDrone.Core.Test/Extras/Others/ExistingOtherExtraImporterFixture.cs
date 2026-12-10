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
using NzbDrone.Core.Extras.Others;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Extras.Others
{
    [TestFixture]
    public class ExistingOtherExtraImporterFixture : CoreTest<ExistingOtherExtraImporter>
    {
        private Series _series;
        private WorkFile _japaneseFile;
        private WorkFile _englishFile;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Path = @"C:\Test\Series Title".AsOsAgnostic() };
            _japaneseFile = new WorkFile { Id = 6, RelativePath = "Series Title v08 (Japanese).cbz", VolumeNumber = 8 };
            _englishFile = new WorkFile { Id = 7, RelativePath = "Series Title v08 (English).cbz", VolumeNumber = 8 };

            var japanese = new Work { Id = 1, Kind = WorkKind.Volume, Number = 8, FileState = WorkFileState.Direct, WorkFiles = new LazyLoaded<List<WorkFile>>(new List<WorkFile> { _japaneseFile }) };

            Mocker.GetMock<IExtraFileService<OtherExtraFile>>()
                  .Setup(s => s.GetFilesBySeries(1))
                  .Returns(new List<OtherExtraFile>());

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(_series.Path, false))
                  .Returns(new List<string>());

            Mocker.GetMock<IAggregationService>()
                  .Setup(s => s.Augment(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Callback<LocalWork, DownloadClientItem>((l, _) => l.Works = new List<Work> { japanese });
        }

        [Test]
        public void should_link_extra_file_to_archive_with_same_name()
        {
            var extra = Path.Combine(_series.Path, "Series Title v08 (English).nfo");

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesBySeries(1))
                  .Returns(new List<WorkFile> { _japaneseFile, _englishFile });

            Subject.ProcessFiles(_series, new List<string> { extra }, new List<string>(), null).ToList();

            Mocker.GetMock<IExtraFileService<OtherExtraFile>>()
                  .Verify(s => s.Upsert(It.Is<List<OtherExtraFile>>(l => l.Single().WorkFileId == 7)), Times.Once());
        }

        [Test]
        public void should_link_extra_file_of_untracked_archive_to_file_of_its_volume()
        {
            var extra = Path.Combine(_series.Path, "Series Title v08 (English).nfo");

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesBySeries(1))
                  .Returns(new List<WorkFile> { _japaneseFile });

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(_series.Path, false))
                  .Returns(new List<string> { Path.Combine(_series.Path, _japaneseFile.RelativePath), Path.Combine(_series.Path, _englishFile.RelativePath), extra });

            Subject.ProcessFiles(_series, new List<string> { extra }, new List<string>(), null).ToList();

            Mocker.GetMock<IExtraFileService<OtherExtraFile>>()
                  .Verify(s => s.Upsert(It.Is<List<OtherExtraFile>>(l => l.Single().WorkFileId == 6)), Times.Once());
        }
    }
}
