using System.Collections.Generic;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class SharedWorkFileDeletionServiceFixture : CoreTest<SharedWorkFileDeletionService>
    {
        private Series _series;
        private Series _magazine;
        private WorkFile _shared;
        private WorkFile _own;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Path = @"C:\Test\Series Title".AsOsAgnostic() };
            _magazine = new Series { Id = 2, Path = @"C:\Test\Weekly Series Title Magazine".AsOsAgnostic(), SeriesType = SeriesType.Magazine };
            _shared = new WorkFile { Id = 10, SeriesId = 1, RelativePath = "Series Title - c823.cbz", Works = new List<Work> { new Work { Id = 823 } } };
            _own = new WorkFile { Id = 11, SeriesId = 1, RelativePath = "Series Title - v84.cbz", Works = new List<Work> { new Work { Id = 84 } } };

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesBySeries(1))
                  .Returns(new List<WorkFile> { _shared, _own });

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesBySeries(2))
                  .Returns(new List<WorkFile>());

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.FindHolders(_series, It.IsAny<List<int>>(), It.IsAny<ICollection<int>>()))
                  .Returns<Series, List<int>, ICollection<int>>((_, ids, excluded) => ids.SequenceEqual(new[] { 823 }) && (excluded == null || !excluded.Contains(2)) ? new List<Series> { _magazine } : new List<Series>());

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.Move(_series, _magazine, _shared, It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()))
                  .Returns(new RenamedWorkFile { WorkFile = _shared });
        }

        private void Delete(bool deleteFiles, params Series[] series)
        {
            Subject.Handle(new SeriesDeletedEvent(series.ToList(), deleteFiles, false));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_move_shared_files_to_the_next_holder(bool deleteFiles)
        {
            Delete(deleteFiles, _series);

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Verify(v => v.Move(_series, _magazine, _shared, It.Is<List<int>>(ids => ids.Single() == 823), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()), Times.Once());

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Verify(v => v.Move(It.IsAny<Series>(), It.IsAny<Series>(), _own, It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_decide_for_every_chapter_part_before_moving_any()
        {
            var parts = Enumerable.Range(1, 3).Select(p => new WorkFile { Id = 20 + p, SeriesId = 1, IsChapterPart = true, ChapterPart = p, ChapterPartTotal = p == 3 ? 3 : null, Works = new List<Work> { new Work { Id = 823 } } }).ToList();
            var moved = 0;

            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesBySeries(1)).Returns(parts);

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.Move(_series, _magazine, It.IsAny<WorkFile>(), It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()))
                  .Callback(() => moved++)
                  .Returns<Series, Series, WorkFile, List<int>, List<WorkFileWork>, string>((s, t, f, i, d, p) => new RenamedWorkFile { WorkFile = f });

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.HoldsFile(It.IsAny<List<Series>>(), It.IsAny<List<int>>(), It.IsAny<WorkFile>()))
                  .Returns(() => moved >= 2);

            Delete(true, _series);

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Verify(v => v.Move(_series, _magazine, It.IsAny<WorkFile>(), It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()), Times.Exactly(3));
        }

        [Test]
        public void should_decide_for_every_selected_file_before_moving_any()
        {
            var parts = Enumerable.Range(1, 3).Select(p => new WorkFile { Id = 20 + p, SeriesId = 1, IsChapterPart = true, ChapterPart = p, ChapterPartTotal = p == 3 ? 3 : null, Works = new List<Work> { new Work { Id = 823 } } }).ToList();
            var moved = 0;

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.Move(_series, _magazine, It.IsAny<WorkFile>(), It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()))
                  .Callback(() => moved++)
                  .Returns<Series, Series, WorkFile, List<int>, List<WorkFileWork>, string>((s, t, f, i, d, p) => new RenamedWorkFile { WorkFile = f });

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.HoldsFile(It.IsAny<List<Series>>(), It.IsAny<List<int>>(), It.IsAny<WorkFile>()))
                  .Returns(() => moved >= 2);

            Subject.Delete(_series, parts, false);

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Verify(v => v.Move(_series, _magazine, It.IsAny<WorkFile>(), It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()), Times.Exactly(3));
        }

        [Test]
        public void should_decide_for_every_deleted_series_before_moving_any()
        {
            var other = new Series { Id = 3, Path = @"C:\Test\Other".AsOsAgnostic() };
            var otherFile = new WorkFile { Id = 30, SeriesId = 3, RelativePath = "Other - c823.cbz", Works = new List<Work> { new Work { Id = 823 } } };
            var moved = 0;

            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesBySeries(1)).Returns(new List<WorkFile> { _shared });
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

            Delete(true, _series, other);

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Verify(v => v.Move(It.IsAny<Series>(), _magazine, It.IsAny<WorkFile>(), It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()), Times.Exactly(2));
        }

        [Test]
        public void should_decide_for_every_series_of_a_bulk_delete_before_moving_any()
        {
            var other = new Series { Id = 3, Path = @"C:\Test\Other".AsOsAgnostic() };
            var otherFile = new WorkFile { Id = 30, SeriesId = 3, RelativePath = "Other - c823.cbz", Works = new List<Work> { new Work { Id = 823 } } };
            var moved = 0;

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

            Subject.Delete(new List<SeriesFileGroup> { new(_series, new List<WorkFile> { _shared }), new(other, new List<WorkFile> { otherFile }) }, false, new[] { 1, 3 });

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Verify(v => v.Move(It.IsAny<Series>(), _magazine, It.IsAny<WorkFile>(), It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()), Times.Exactly(2));
        }

        [Test]
        public void should_not_delete_a_linked_file_twice_in_one_request()
        {
            var link = new WorkFile { Id = 20, SeriesId = 2, RelativePath = "Series Title Magazine - Series Title 823.cbz", Works = new List<Work> { new Work { Id = 823 } } };

            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWorks(It.IsAny<List<int>>())).Returns(new List<WorkFile> { _shared, link });
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(2)).Returns(_magazine);

            Subject.Delete(new List<SeriesFileGroup> { new(_series, new List<WorkFile> { _shared }), new(_magazine, new List<WorkFile> { link }) }, true, new[] { 1, 2 });

            Mocker.GetMock<IDeleteMediaFiles>().Verify(v => v.DeleteWorkFile(_magazine, link), Times.Once());
        }

        [Test]
        public void should_complete_the_delete_after_handing_a_file_over()
        {
            Subject.Delete(_series, _shared, false);

            Mocker.GetMock<NzbDrone.Core.Messaging.Events.IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<NzbDrone.Core.MediaFiles.Events.DeleteCompletedEvent>()), Times.Once());
        }

        [Test]
        public void should_complete_a_series_delete_after_handing_a_file_over()
        {
            Delete(false, _series);

            Mocker.GetMock<NzbDrone.Core.Messaging.Events.IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<NzbDrone.Core.MediaFiles.Events.DeleteCompletedEvent>()), Times.Once());
        }

        [Test]
        public void should_not_move_when_the_holder_has_its_own_file()
        {
            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.HoldsFile(It.IsAny<List<Series>>(), It.IsAny<List<int>>(), It.IsAny<WorkFile>()))
                  .Returns(true);

            Delete(true, _series);

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Verify(v => v.Move(It.IsAny<Series>(), It.IsAny<Series>(), It.IsAny<WorkFile>(), It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_not_move_into_a_series_deleted_at_the_same_time()
        {
            Delete(true, _series, _magazine);

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Verify(v => v.Move(It.IsAny<Series>(), It.IsAny<Series>(), It.IsAny<WorkFile>(), It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_move_an_explicitly_deleted_file_to_the_next_holder()
        {
            Subject.Delete(_series, _shared, false);

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Verify(v => v.Move(_series, _magazine, _shared, It.Is<List<int>>(ids => ids.Single() == 823), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()), Times.Once());

            Mocker.GetMock<IDeleteMediaFiles>()
                  .Verify(v => v.DeleteWorkFile(It.IsAny<Series>(), It.IsAny<WorkFile>()), Times.Never());
        }

        [Test]
        public void should_only_delete_own_copy_when_the_holder_has_its_own_file()
        {
            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.HoldsFile(It.IsAny<List<Series>>(), It.IsAny<List<int>>(), It.IsAny<WorkFile>()))
                  .Returns(true);

            Subject.Delete(_series, _shared, false);

            Mocker.GetMock<IDeleteMediaFiles>()
                  .Verify(v => v.DeleteWorkFile(_series, _shared), Times.Once());

            Mocker.GetMock<IDeleteMediaFiles>()
                  .Verify(v => v.DeleteWorkFile(_magazine, It.IsAny<WorkFile>()), Times.Never());
        }

        [Test]
        public void should_delete_linked_files_of_the_same_works_everywhere()
        {
            var link = new WorkFile { Id = 20, SeriesId = 2, RelativePath = "Series Title Magazine - Series Title 823.cbz", Works = new List<Work> { new Work { Id = 823 } } };
            var issue = new WorkFile { Id = 21, SeriesId = 2, RelativePath = "Series Title Magazine 2016-20.cbz", Works = new List<Work> { new Work { Id = 823 }, new Work { Id = 900 } } };

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWorks(It.IsAny<List<int>>()))
                  .Returns(new List<WorkFile> { _shared, link, issue });

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(2))
                  .Returns(_magazine);

            Subject.Delete(_series, _shared, true);

            Mocker.GetMock<IDeleteMediaFiles>()
                  .Verify(v => v.DeleteWorkFile(_series, _shared), Times.Once());

            Mocker.GetMock<IDeleteMediaFiles>()
                  .Verify(v => v.DeleteWorkFile(_magazine, link), Times.Once());

            Mocker.GetMock<IDeleteMediaFiles>()
                  .Verify(v => v.DeleteWorkFile(_magazine, issue), Times.Never());

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Verify(v => v.Move(It.IsAny<Series>(), It.IsAny<Series>(), It.IsAny<WorkFile>(), It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_delete_only_the_matching_chapter_part_everywhere()
        {
            _shared.IsChapterPart = true;
            _shared.ChapterPart = 1;
            var first = new WorkFile { Id = 20, SeriesId = 2, IsChapterPart = true, ChapterPart = 1, Works = new List<Work> { new Work { Id = 823 } } };
            var second = new WorkFile { Id = 21, SeriesId = 2, IsChapterPart = true, ChapterPart = 2, Works = new List<Work> { new Work { Id = 823 } } };
            var whole = new WorkFile { Id = 22, SeriesId = 2, Works = new List<Work> { new Work { Id = 823 } } };

            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWorks(It.IsAny<List<int>>())).Returns(new List<WorkFile> { _shared, first, second, whole });
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(2)).Returns(_magazine);

            Subject.Delete(_series, _shared, true);

            Mocker.GetMock<IDeleteMediaFiles>().Verify(v => v.DeleteWorkFile(_magazine, first), Times.Once());
            Mocker.GetMock<IDeleteMediaFiles>().Verify(v => v.DeleteWorkFile(_magazine, second), Times.Never());
            Mocker.GetMock<IDeleteMediaFiles>().Verify(v => v.DeleteWorkFile(_magazine, whole), Times.Never());
        }

        [Test]
        public void should_unmonitor_works_of_a_handed_over_file_when_set()
        {
            Mocker.GetMock<NzbDrone.Core.Configuration.IConfigService>().SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedChapters).Returns(true);

            Subject.Delete(_series, _shared, false);

            Mocker.GetMock<IWorkService>().Verify(v => v.SetMonitored(1, It.Is<IEnumerable<int>>(ids => ids.Single() == 823), false), Times.Once());
        }

        [Test]
        public void should_not_move_into_a_series_whose_file_is_deleted_in_the_same_request()
        {
            Subject.Delete(_series, _shared, false, new[] { 2 });

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Verify(v => v.Move(It.IsAny<Series>(), It.IsAny<Series>(), It.IsAny<WorkFile>(), It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()), Times.Never());

            Mocker.GetMock<IDeleteMediaFiles>()
                  .Verify(v => v.DeleteWorkFile(_series, _shared), Times.Once());
        }
    }
}
