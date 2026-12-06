using System.Collections.Generic;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class DeleteSeriesFilesHandOverFixture : CoreTest<NzbDrone.Core.MediaFiles.MediaFileDeletionService>
    {
        private Series _series;
        private Series _magazine;
        private WorkFile _workFile;

        [SetUp]
        public void Setup()
        {
            var root = @"C:\Test\Comics".AsOsAgnostic();

            _series = new Series { Id = 1, Path = @"C:\Test\Comics\Series Title".AsOsAgnostic() };
            _magazine = new Series { Id = 2, Path = @"C:\Test\Comics\Weekly Series Title Magazine".AsOsAgnostic() };
            _workFile = new WorkFile { Id = 5, SeriesId = 1, RelativePath = "Series Title - c823.cbz", Works = new List<Work> { new() { Id = 823 } } };

            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(1)).Returns(_series);
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesBySeries(1)).Returns(new List<WorkFile> { _workFile });
            Mocker.GetMock<IRootFolderService>().Setup(s => s.GetBestRootFolderPath(It.IsAny<string>())).Returns(root);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(It.IsAny<string>())).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(It.IsAny<string>())).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(root)).Returns(new[] { _series.Path });
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetParentFolder(It.IsAny<string>())).Returns<string>(p => System.IO.Path.GetDirectoryName(p));

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.FindHolders(_series, It.Is<List<int>>(ids => ids.Single() == 823), It.Is<ICollection<int>>(ids => ids.Contains(1))))
                  .Returns(new List<Series> { _magazine });

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.Move(_series, _magazine, _workFile, It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()))
                  .Returns(new RenamedWorkFile { WorkFile = _workFile });
        }

        [Test]
        public void should_hand_a_file_to_the_next_holder_instead_of_deleting_it()
        {
            Subject.Execute(new DeleteSeriesFilesCommand { SeriesIds = new List<int> { 1 } });

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Verify(v => v.Move(_series, _magazine, _workFile, It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()), Times.Once());

            Mocker.GetMock<IRecycleBinProvider>()
                  .Verify(v => v.DeleteMedia(It.IsAny<string>(), It.IsAny<string>()), Times.Never());

            Mocker.GetMock<NzbDrone.Core.Messaging.Events.IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<NzbDrone.Core.MediaFiles.Events.DeleteCompletedEvent>()), Times.Once());
        }

        [Test]
        public void should_unmonitor_works_of_a_handed_over_file_when_set()
        {
            Mocker.GetMock<NzbDrone.Core.Configuration.IConfigService>().SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedChapters).Returns(true);

            Subject.Execute(new DeleteSeriesFilesCommand { SeriesIds = new List<int> { 1 } });

            Mocker.GetMock<IWorkService>().Verify(v => v.SetMonitored(1, It.Is<IEnumerable<int>>(ids => ids.Single() == 823), false), Times.Once());
        }

        [Test]
        public void should_decide_for_every_selected_series_before_moving_any()
        {
            var other = new Series { Id = 3, Path = @"C:\Test\Comics\Other".AsOsAgnostic() };
            var otherFile = new WorkFile { Id = 6, SeriesId = 3, RelativePath = "Other - c823.cbz", Works = new List<Work> { new() { Id = 823 } } };
            var moved = 0;

            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(3)).Returns(other);
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesBySeries(3)).Returns(new List<WorkFile> { otherFile });

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.FindHolders(It.IsAny<Series>(), It.IsAny<List<int>>(), It.IsAny<ICollection<int>>()))
                  .Returns(new List<Series> { _magazine });

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.Move(It.IsAny<Series>(), _magazine, It.IsAny<WorkFile>(), It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()))
                  .Callback(() => moved++)
                  .Returns<Series, Series, WorkFile, List<int>, List<WorkFileWork>, string>((s, t, f, i, d, p) => new RenamedWorkFile { WorkFile = f });

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.HoldsFile(It.IsAny<List<Series>>(), It.IsAny<List<int>>(), It.IsAny<WorkFile>()))
                  .Returns(() => moved >= 1);

            Subject.Execute(new DeleteSeriesFilesCommand { SeriesIds = new List<int> { 1, 3 } });

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Verify(v => v.Move(It.IsAny<Series>(), _magazine, It.IsAny<WorkFile>(), It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()), Times.Exactly(2));
        }

        [Test]
        public void should_keep_planned_hand_over_when_a_later_file_fails()
        {
            var broken = new WorkFile { Id = 7, SeriesId = 1, RelativePath = "Series Title - c824.cbz", Works = new List<Work> { new() { Id = 824 } } };

            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesBySeries(1)).Returns(new List<WorkFile> { _workFile, broken });
            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.FindHolders(_series, It.Is<List<int>>(ids => ids.Single() == 824), It.IsAny<ICollection<int>>()))
                  .Throws(new System.ApplicationException("Expected query to return 2 rows but returned 1"));

            Subject.Execute(new DeleteSeriesFilesCommand { SeriesIds = new List<int> { 1 } });

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Verify(v => v.Move(_series, _magazine, _workFile, It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_delete_when_the_holder_has_its_own_file()
        {
            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.HoldsFile(It.IsAny<List<Series>>(), It.IsAny<List<int>>(), It.IsAny<WorkFile>()))
                  .Returns(true);

            Subject.Execute(new DeleteSeriesFilesCommand { SeriesIds = new List<int> { 1 } });

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Delete(_workFile, DeleteMediaFileReason.Manual), Times.Once());
        }
    }
}
