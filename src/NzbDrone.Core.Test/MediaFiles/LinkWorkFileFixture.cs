using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class LinkWorkFileFixture : CoreTest<SharedWorkFileService>
    {
        private Series _series;
        private Series _magazine;
        private Work _chapter;
        private WorkFile _imported;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Path = @"C:\Test\Series Title".AsOsAgnostic(), Monitored = true };
            _magazine = new Series { Id = 2, Path = @"C:\Test\Weekly Series Title Magazine".AsOsAgnostic(), SeriesType = SeriesType.Magazine, Monitored = true };
            _chapter = new Work { Id = 823, SeriesId = 1, Kind = WorkKind.Chapter };
            _imported = new WorkFile { Id = 10, SeriesId = 1, RelativePath = "Series Title - c823.cbz", Works = new List<Work> { _chapter } };

            Mocker.GetMock<IConfigService>().SetupGet(s => s.SharedWorkFiles).Returns(SharedWorkFileMode.HardLink);

            Mocker.GetMock<IWorkLinkRepository>()
                  .Setup(s => s.GetByWorkIds(It.IsAny<List<int>>()))
                  .Returns(new List<WorkLink> { new() { WorkId = 823, SeriesId = 1, Monitored = true }, new() { WorkId = 823, SeriesId = 2, Monitored = true } });

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns<IEnumerable<int>>(ids => new List<Series> { _series, _magazine }.Where(s => ids.Contains(s.Id)).ToList());

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWorks(It.IsAny<List<int>>()))
                  .Returns(new List<WorkFile> { _imported });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(2))
                  .Returns(new SeriesWorks { Works = new List<Work> { new() { Id = 823, SeriesId = 2, Kind = WorkKind.Chapter } } });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(2, It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { new() { Id = 823, SeriesId = 2, Kind = WorkKind.Chapter } });
        }

        private void GivenMount(string path, string root)
        {
            var mount = new Mock<IMount>();
            mount.SetupGet(m => m.RootDirectory).Returns(root);

            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetMount(path)).Returns(mount.Object);
        }

        private void Import()
        {
            var localWork = new LocalWork { Series = _series, Works = new List<Work> { _chapter } };

            Subject.Handle(new ChapterImportedEvent(localWork, _imported, new List<DeletedWorkFile>(), true, null));
        }

        [Test]
        public void should_not_create_folders_when_mounts_differ()
        {
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(It.IsAny<string>())).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(Path.Combine(_series.Path, "Series Title - c823.cbz"))).Returns(false);
            GivenMount(_series.Path, "/mnt/a");
            GivenMount(_magazine.Path, "/mnt/b");

            Import();

            Mocker.GetMock<IMoveWorkFiles>()
                  .Verify(v => v.LinkWorkFile(It.IsAny<WorkFile>(), It.IsAny<Series>(), It.IsAny<List<Work>>(), It.IsAny<TransferMode>()), Times.Never());
        }

        [Test]
        public void should_compare_mounts_of_the_folders_holding_the_files()
        {
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(It.IsAny<string>())).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(Path.Combine(_series.Path, "Series Title - c823.cbz"))).Returns(false);
            GivenMount(Path.Combine(_series.Path, "Series Title - c823.cbz"), "C:\\");
            GivenMount(_series.Path, "C:\\Comics");
            GivenMount(_magazine.Path, "C:\\Comics");

            Import();

            Mocker.GetMock<IMoveWorkFiles>()
                  .Verify(v => v.LinkWorkFile(It.IsAny<WorkFile>(), _magazine, It.IsAny<List<Work>>(), TransferMode.HardLink), Times.Once());
        }

        [Test]
        public void should_continue_when_cleanup_after_a_failed_link_fails()
        {
            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.LinkWorkFile(It.IsAny<WorkFile>(), _magazine, It.IsAny<List<Work>>(), TransferMode.HardLink))
                  .Throws(new IOException("Permission denied"));

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_magazine.Path)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.RemoveEmptySubfolders(_magazine.Path)).Throws(new UnauthorizedAccessException("denied"));

            Assert.DoesNotThrow(Import);

            ExceptionVerification.ExpectedWarns(2);
        }

        [Test]
        public void should_warn_when_linking_fails()
        {
            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.LinkWorkFile(It.IsAny<WorkFile>(), _magazine, It.IsAny<List<Work>>(), TransferMode.HardLink))
                  .Throws(new IOException("Permission denied"));

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_magazine.Path)).Returns(true);

            Import();

            ExceptionVerification.ExpectedWarns(1);
            Mocker.GetMock<IDiskProvider>().Verify(v => v.RemoveEmptySubfolders(_magazine.Path), Times.Once());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.IsAny<WorkFile>()), Times.Never());
        }
    }
}
