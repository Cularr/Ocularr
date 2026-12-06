using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.Extras.Others;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Core.Works.Events;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class LostWorkFileHolderFixture : CoreTest<LostWorkFileService>
    {
        private Series _series;
        private Series _magazine;
        private Series _other;
        private WorkFile _workFile;
        private List<WorkFile> _files;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Path = @"C:\Test\Manga".AsOsAgnostic(), SeriesType = SeriesType.Manga };
            _magazine = new Series { Id = 2, Path = @"C:\Test\Magazine".AsOsAgnostic(), SeriesType = SeriesType.Magazine, Monitored = true, Added = new DateTime(2019, 1, 1) };
            _other = new Series { Id = 3, Path = @"C:\Test\Other".AsOsAgnostic(), SeriesType = SeriesType.Manga, Monitored = true, Added = new DateTime(2020, 1, 1) };
            _workFile = new WorkFile { Id = 20, SeriesId = 1, RelativePath = "Manga - c179.cbz", Works = new List<Work> { new() { Id = 179 } } };
            _files = new List<WorkFile> { _workFile };

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWorks(It.IsAny<List<int>>()))
                  .Returns(() => _files);

            Mocker.GetMock<IWorkFileWorkRepository>()
                  .Setup(s => s.GetByWorkFileId(20))
                  .Returns(new List<WorkFileWork> { new() { Id = 5, WorkFileId = 20, WorkId = 179 } });

            Mocker.GetMock<IWorkLinkRepository>()
                  .Setup(s => s.GetByWorkIds(It.IsAny<List<int>>()))
                  .Returns(new List<WorkLink> { new() { SeriesId = 2, WorkId = 179, Monitored = true }, new() { SeriesId = 3, WorkId = 179, Monitored = true } });

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns<IEnumerable<int>>(ids => new[] { _magazine, _other }.Where(s => ids.Contains(s.Id)).ToList());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                  .Returns<int, IEnumerable<int>>((seriesId, ids) => ids.Select(id => new Work { Id = id, SeriesId = seriesId }).ToList());

            Mocker.GetMock<IWorkService>().Setup(s => s.GetSeriesWorks(It.IsAny<int>())).Returns(new SeriesWorks());
            Mocker.GetMock<IMetadataFileService>().Setup(s => s.GetFilesByWorkFile(It.IsAny<int>())).Returns(new List<MetadataFile>());
            Mocker.GetMock<IOtherExtraFileService>().Setup(s => s.GetFilesByWorkFile(It.IsAny<int>())).Returns(new List<OtherExtraFile>());
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(It.IsAny<string>())).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetParentFolder(It.IsAny<string>())).Returns<string>(p => Path.GetDirectoryName(p));

            Mocker.SetConstant<ISharedWorkFileTransfer>(Mocker.Resolve<SharedWorkFileTransfer>());
        }

        private void Refresh()
        {
            Subject.Handle(new WorkInfoRefreshedEvent(_series, new List<Work>(), new List<Work>(), new List<Work> { new() { Id = 179, SeriesId = 1 } }));
        }

        [Test]
        public void should_hand_file_to_series_when_only_magazine_holds_it()
        {
            _files.Add(new WorkFile { Id = 21, SeriesId = 2, RelativePath = "Series Title Magazine 179.cbz", Works = new List<Work> { new() { Id = 179 } } });

            Refresh();

            Mocker.GetMock<IMoveWorkFiles>()
                  .Verify(v => v.MoveWorkFile(It.Is<WorkFile>(f => f.Id == 20), _other), Times.Once());
        }

        [Test]
        public void should_recycle_extra_files_of_a_deleted_file()
        {
            _files.Add(new WorkFile { Id = 22, SeriesId = 3, RelativePath = "Other 179.cbz", Works = new List<Work> { new() { Id = 179 } } });

            Mocker.GetMock<IMetadataFileService>()
                  .Setup(s => s.GetFilesByWorkFile(20))
                  .Returns(new List<MetadataFile> { new() { SeriesId = 1, WorkFileId = 20, RelativePath = "Manga - c179.xml" } });

            Refresh();

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_workFile, DeleteMediaFileReason.NoLinkedChapters), Times.Once());
            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(Path.Combine(_series.Path, "Manga - c179.xml"), It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_delete_record_when_a_sidecar_cannot_be_recycled()
        {
            _files.Add(new WorkFile { Id = 22, SeriesId = 3, RelativePath = "Other 179.cbz", Works = new List<Work> { new() { Id = 179 } } });

            Mocker.GetMock<IMetadataFileService>()
                  .Setup(s => s.GetFilesByWorkFile(20))
                  .Returns(new List<MetadataFile> { new() { SeriesId = 1, WorkFileId = 20, RelativePath = "Manga - c179.xml" } });
            Mocker.GetMock<IRecycleBinProvider>()
                  .Setup(s => s.DeleteFile(Path.Combine(_series.Path, "Manga - c179.xml"), It.IsAny<string>()))
                  .Throws(new IOException("in use"));

            Refresh();

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(Path.Combine(_series.Path, "Manga - c179.xml"), It.IsAny<string>()), Times.Once());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_workFile, DeleteMediaFileReason.NoLinkedChapters), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
