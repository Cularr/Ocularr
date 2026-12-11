using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Crypto;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Download.Pending.PendingReleaseServiceTests
{
    [TestFixture]
    public class RemovePendingFixture : CoreTest<PendingReleaseService>
    {
        private List<PendingRelease> _pending;
        private Work _chapter;

        [SetUp]
        public void Setup()
        {
            _pending = new List<PendingRelease>();

            _chapter = Builder<Work>.CreateNew()
                                    .Build();

            Mocker.GetMock<IPendingReleaseRepository>()
                 .Setup(s => s.AllBySeriesId(It.IsAny<int>()))
                 .Returns(_pending);

            Mocker.GetMock<IPendingReleaseRepository>()
                  .Setup(s => s.All())
                  .Returns(_pending);

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<int>()))
                  .Returns(new Series());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Series> { new Series() });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<Series>()))
                  .Returns(new RemoteWork { Works = new List<Work> { _chapter } });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(It.IsAny<ParsedWorkInfo>(), It.IsAny<Series>()))
                  .Returns(new List<Work> { _chapter });
        }

        private void AddPending(int id, int volumeNumber, int[] chapters)
        {
            _pending.Add(new PendingRelease
            {
                Id = id,
                Title = "Series.Title.S01E05.abc-Ocularr",
                ParsedWorkInfo = new ParsedWorkInfo { VolumeNumbers = [volumeNumber], ChapterNumbers = chapters.Select(c => (decimal)c).ToArray() },
                Release = Builder<ReleaseInfo>.CreateNew().Build()
            });
        }

        private void AddPendingWork(int id, int workId)
        {
            _pending.Add(new PendingRelease
            {
                Id = id,
                Title = "Series.Title.Origins.abc-Ocularr",
                ParsedWorkInfo = new ParsedWorkInfo { VolumeNumbers = [], ChapterNumbers = [], WorkId = workId },
                Release = Builder<ReleaseInfo>.CreateNew().Build()
            });
        }

        private void GivenMappedTo(int index, Work work)
        {
            var info = _pending[index].ParsedWorkInfo;

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.Is<ParsedWorkInfo>(p => p == info), It.IsAny<Series>()))
                  .Returns(new RemoteWork { Works = new List<Work> { work } });
        }

        private void InitializeReleases()
        {
            Subject.Handle(new ApplicationStartedEvent());
        }

        [Test]
        public void should_remove_same_release()
        {
            AddPending(id: 1, volumeNumber: 2, chapters: new[] { 3 });

            var queueId = HashConverter.GetHashInt31($"pending-{1}");

            InitializeReleases();
            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(1);
        }

        [Test]
        public void should_remove_multiple_releases_release()
        {
            AddPending(id: 1, volumeNumber: 2, chapters: new[] { 1 });
            AddPending(id: 2, volumeNumber: 2, chapters: new[] { 2 });
            AddPending(id: 3, volumeNumber: 2, chapters: new[] { 3 });
            AddPending(id: 4, volumeNumber: 2, chapters: new[] { 3 });

            var queueId = HashConverter.GetHashInt31($"pending-{3}");

            InitializeReleases();
            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(3, 4);
        }

        [Test]
        public void should_not_remove_different_volume()
        {
            AddPending(id: 1, volumeNumber: 2, chapters: new[] { 1 });
            AddPending(id: 2, volumeNumber: 2, chapters: new[] { 1 });
            AddPending(id: 3, volumeNumber: 3, chapters: new[] { 1 });
            AddPending(id: 4, volumeNumber: 3, chapters: new[] { 1 });

            var queueId = HashConverter.GetHashInt31($"pending-{1}");

            InitializeReleases();
            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(1, 2);
        }

        [Test]
        public void should_not_remove_different_chapters()
        {
            AddPending(id: 1, volumeNumber: 2, chapters: new[] { 1 });
            AddPending(id: 2, volumeNumber: 2, chapters: new[] { 1 });
            AddPending(id: 3, volumeNumber: 2, chapters: new[] { 2 });
            AddPending(id: 4, volumeNumber: 2, chapters: new[] { 3 });

            var queueId = HashConverter.GetHashInt31($"pending-{1}");

            InitializeReleases();
            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(1, 2);
        }

        [Test]
        public void should_not_remove_multichapters()
        {
            AddPending(id: 1, volumeNumber: 2, chapters: new[] { 1 });
            AddPending(id: 2, volumeNumber: 2, chapters: new[] { 1, 2 });

            var queueId = HashConverter.GetHashInt31($"pending-{1}");

            InitializeReleases();
            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(1);
        }

        [Test]
        public void should_not_remove_singlechapters()
        {
            AddPending(id: 1, volumeNumber: 2, chapters: new[] { 1 });
            AddPending(id: 2, volumeNumber: 2, chapters: new[] { 1, 2 });

            var queueId = HashConverter.GetHashInt31($"pending-{2}");

            InitializeReleases();
            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(2);
        }

        [Test]
        public void should_not_remove_release_with_other_issue_label()
        {
            AddPending(id: 1, volumeNumber: 0, chapters: new int[0]);
            _pending[0].ParsedWorkInfo.IssueLabel = "27AU";
            AddPending(id: 2, volumeNumber: 0, chapters: new int[0]);
            _pending[1].ParsedWorkInfo.IssueLabel = "28AU";

            var queueId = HashConverter.GetHashInt31($"pending-{1}");

            InitializeReleases();
            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(1);
        }

        [Test]
        public void should_remove_release_with_equivalent_issue_label()
        {
            AddPending(id: 1, volumeNumber: 0, chapters: new int[0]);
            _pending[0].ParsedWorkInfo.IssueLabel = "078.BEY";
            AddPending(id: 2, volumeNumber: 0, chapters: new int[0]);
            _pending[1].ParsedWorkInfo.IssueLabel = "78.bey";

            var queueId = HashConverter.GetHashInt31($"pending-{1}");

            InitializeReleases();
            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(1, 2);
        }

        [Test]
        public void should_not_remove_other_work_without_number()
        {
            AddPendingWork(id: 1, workId: 7);
            AddPendingWork(id: 2, workId: 8);

            var queueId = HashConverter.GetHashInt31($"pending-{1}");

            InitializeReleases();
            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(1);
        }

        [Test]
        public void should_not_remove_other_chapter_part()
        {
            AddPending(id: 1, volumeNumber: 11, chapters: new[] { 67 });
            _pending[0].ParsedWorkInfo.IsChapterPart = true;
            _pending[0].ParsedWorkInfo.ChapterPart = 1;
            AddPending(id: 2, volumeNumber: 11, chapters: new[] { 67 });
            _pending[1].ParsedWorkInfo.IsChapterPart = true;
            _pending[1].ParsedWorkInfo.ChapterPart = 2;

            var queueId = HashConverter.GetHashInt31($"pending-{1}");

            InitializeReleases();
            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(1);
        }

        [Test]
        public void should_remove_other_naming_of_same_extra()
        {
            var extra = new Work { Id = 5, Kind = WorkKind.Chapter, Number = 49.2m, CountType = WorkCountType.Extra };
            AddPending(id: 1, volumeNumber: 6, chapters: new[] { 49 });
            _pending[0].ParsedWorkInfo.IsChapterPart = true;
            _pending[0].ParsedWorkInfo.IsDecimalChapterPart = true;
            _pending[0].ParsedWorkInfo.ChapterPart = 2;
            AddPending(id: 2, volumeNumber: 6, chapters: new int[0]);
            _pending[1].ParsedWorkInfo.ChapterNumbers = [49.2m];
            GivenMappedTo(0, extra);
            GivenMappedTo(1, extra);

            var queueId = HashConverter.GetHashInt31($"pending-{1}");

            InitializeReleases();
            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(1, 2);
        }

        [Test]
        public void should_not_remove_named_part_of_chapter_next_to_extra()
        {
            AddPending(id: 1, volumeNumber: 6, chapters: new[] { 49 });
            _pending[0].ParsedWorkInfo.IsChapterPart = true;
            _pending[0].ParsedWorkInfo.IsDecimalChapterPart = true;
            _pending[0].ParsedWorkInfo.ChapterPart = 2;
            AddPending(id: 2, volumeNumber: 6, chapters: new[] { 49 });
            _pending[1].ParsedWorkInfo.IsChapterPart = true;
            _pending[1].ParsedWorkInfo.ChapterPart = 2;
            GivenMappedTo(0, new Work { Id = 5, Kind = WorkKind.Chapter, Number = 49.2m, CountType = WorkCountType.Extra });
            GivenMappedTo(1, new Work { Id = 6, Kind = WorkKind.Chapter, Number = 49m });

            var queueId = HashConverter.GetHashInt31($"pending-{1}");

            InitializeReleases();
            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(1);
        }

        [Test]
        public void should_not_remove_other_absolute_chapter()
        {
            AddPending(id: 1, volumeNumber: 0, chapters: new int[0]);
            _pending[0].ParsedWorkInfo.AbsoluteChapterNumbers = [67m];
            AddPending(id: 2, volumeNumber: 0, chapters: new int[0]);
            _pending[1].ParsedWorkInfo.AbsoluteChapterNumbers = [68m];

            var queueId = HashConverter.GetHashInt31($"pending-{1}");

            InitializeReleases();
            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(1);
        }

        [Test]
        public void should_not_remove_other_partial_chapter_with_absolute_numbers()
        {
            AddPending(id: 1, volumeNumber: 0, chapters: new int[0]);
            _pending[0].ParsedWorkInfo.AbsoluteChapterNumbers = [67m];
            _pending[0].ParsedWorkInfo.IsChapterPart = true;
            _pending[0].ParsedWorkInfo.IsDecimalChapterPart = true;
            _pending[0].ParsedWorkInfo.ChapterPart = 1;
            AddPending(id: 2, volumeNumber: 0, chapters: new int[0]);
            _pending[1].ParsedWorkInfo.AbsoluteChapterNumbers = [67m];
            _pending[1].ParsedWorkInfo.IsChapterPart = true;
            _pending[1].ParsedWorkInfo.ChapterPart = 2;
            GivenMappedTo(0, new Work { Id = 5, Kind = WorkKind.PartialChapter, Number = 67.1m });
            GivenMappedTo(1, new Work { Id = 6, Kind = WorkKind.PartialChapter, Number = 67.2m });

            var queueId = HashConverter.GetHashInt31($"pending-{1}");

            InitializeReleases();
            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(1);
        }

        [Test]
        public void should_remove_release_with_same_absolute_and_volume_chapter()
        {
            AddPending(id: 1, volumeNumber: 11, chapters: new[] { 67 });
            _pending[0].ParsedWorkInfo.AbsoluteChapterNumbers = [67m];
            AddPending(id: 2, volumeNumber: 11, chapters: new[] { 67 });

            var queueId = HashConverter.GetHashInt31($"pending-{1}");

            InitializeReleases();
            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(1, 2);
        }

        private void AssertRemoved(params int[] ids)
        {
            Mocker.GetMock<IPendingReleaseRepository>().Verify(c => c.DeleteMany(It.Is<IEnumerable<int>>(s => s.SequenceEqual(ids))));

            Mocker.GetMock<IEventAggregator>()
                .Verify(v => v.PublishEvent(It.IsAny<PendingReleasesUpdatedEvent>()), Times.Exactly(2));
        }
    }
}
