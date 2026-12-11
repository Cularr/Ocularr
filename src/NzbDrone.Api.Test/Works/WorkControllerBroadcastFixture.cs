using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Works;
using NzbDrone.Core.Works.Events;
using NzbDrone.SignalR;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Works;
using Ocularr.Http;

namespace NzbDrone.Api.Test.Works
{
    [TestFixture]
    public class WorkControllerBroadcastFixture : TestBase<WorkController>
    {
        private List<SignalRMessage> _messages;

        [SetUp]
        public void Setup()
        {
            _messages = new List<SignalRMessage>();

            Mocker.GetMock<IBroadcastSignalRMessage>().SetupGet(s => s.IsConnected).Returns(true);
            Mocker.GetMock<IBroadcastSignalRMessage>()
                  .Setup(s => s.BroadcastMessage(It.IsAny<SignalRMessage>()))
                  .Callback<SignalRMessage>(m => _messages.Add(m))
                  .Returns(Task.CompletedTask);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(new SeriesWorks());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorkLinks(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<WorkLink> { new() { WorkId = 809, SeriesId = 1 }, new() { WorkId = 809, SeriesId = 2 } });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWork(809))
                  .Returns(GivenWork(1, WorkFileState.Direct));

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(2, It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { GivenWork(2, WorkFileState.Direct) });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { GivenWork(1, WorkFileState.Direct) });

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<int>()))
                  .Returns<int>(id => new NzbDrone.Core.Comic.Series { Id = id, Title = "Series Title", Path = "/manga", QualityProfile = new QualityProfile() });

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<NzbDrone.Core.Comic.Series> { new() { Id = 1, Title = "Series Title" }, new() { Id = 2, Title = "Weekly Series Title Magazine" } });

            GivenFiles();
        }

        private void GivenFiles(params WorkFile[] files)
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesGroupedByWork(It.IsAny<List<int>>()))
                  .Returns(files.ToLookup(_ => 809));
        }

        private static Work GivenWork(int seriesId, WorkFileState fileState)
        {
            return new Work
            {
                Id = 809,
                SeriesId = seriesId,
                FileState = fileState
            };
        }

        private WorkResource Broadcast()
        {
            return ((ResourceChangeMessage<WorkResource>)_messages.First().Body).Resource;
        }

        private void Import()
        {
            var localWork = new LocalWork { Works = new List<Work> { GivenWork(2, WorkFileState.Missing) } };

            Subject.Handle(new ChapterImportedEvent(localWork, new WorkFile { SeriesId = 2 }, new List<DeletedWorkFile>(), true, null));
        }

        [Test]
        public void should_broadcast_imported_work_with_its_series()
        {
            var localWork = new LocalWork { Works = new List<Work> { GivenWork(2, WorkFileState.Missing) } };

            Subject.Handle(new ChapterImportedEvent(localWork, new WorkFile { SeriesId = 2 }, new List<DeletedWorkFile>(), true, null));

            Broadcast().SeriesId.Should().Be(2);
            Broadcast().FileState.Should().Be(WorkFileState.Direct);
        }

        [Test]
        public void should_broadcast_works_with_changed_file_states()
        {
            Subject.Handle(new WorkFileStatesChangedEvent(new List<int> { 2 }, new List<Work> { GivenWork(2, WorkFileState.Missing) }));

            Broadcast().SeriesId.Should().Be(2);
            Broadcast().FileState.Should().Be(WorkFileState.Direct);
        }

        [Test]
        public void should_broadcast_owner_row_last()
        {
            Import();

            _messages.Should().HaveCount(2);
            ((ResourceChangeMessage<WorkResource>)_messages.Last().Body).Resource.SeriesId.Should().Be(1);
        }

        [Test]
        public void should_broadcast_chapter_parts_of_imported_work()
        {
            var work = GivenWork(2, WorkFileState.Partial);
            GivenFiles(new WorkFile { Id = 5, SeriesId = 2, RelativePath = "c809 part 1.cbz", IsChapterPart = true, ChapterPart = 1, ChapterPartTotal = 2 });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(2, It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { work });

            Import();

            Broadcast().ImportedChapterParts.Should().Be(1);
            Broadcast().ExpectedChapterPartTotal.Should().Be(2);
        }

        [Test]
        public void should_not_load_works_without_connected_clients()
        {
            Mocker.GetMock<IBroadcastSignalRMessage>().SetupGet(s => s.IsConnected).Returns(false);

            Import();

            Mocker.GetMock<IWorkService>().Verify(v => v.GetWorks(It.IsAny<int>(), It.IsAny<IEnumerable<int>>()), Times.Never());
        }

        [Test]
        public void should_broadcast_deleted_file_works_with_their_series()
        {
            var workFile = new WorkFile
            {
                SeriesId = 2,
                Works = new LazyLoaded<List<Work>>(new List<Work> { GivenWork(2, WorkFileState.Missing), new() { Id = 810 } })
            };

            Subject.Handle(new WorkFileDeletedEvent(workFile, DeleteMediaFileReason.Manual));

            Broadcast().SeriesId.Should().Be(2);
        }
    }
}
