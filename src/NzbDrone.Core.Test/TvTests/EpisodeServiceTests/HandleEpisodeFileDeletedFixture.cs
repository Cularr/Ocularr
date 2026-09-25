using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.TvTests.ChapterServiceTests
{
    [TestFixture]
    public class HandleChapterFileDeletedFixture : CoreTest<ChapterService>
    {
        private Series _series;
        private ChapterFile _chapterFile;
        private List<Chapter> _chapters;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>
                .CreateNew()
                .Build();

            _chapterFile = Builder<ChapterFile>
                .CreateNew()
                .With(e => e.SeriesId = _series.Id)
                .Build();
        }

        private void GivenSingleChapterFile()
        {
            _chapters = Builder<Chapter>
                .CreateListOfSize(1)
                .All()
                .With(e => e.SeriesId = _series.Id)
                .With(e => e.Monitored = true)
                .Build()
                .ToList();

            Mocker.GetMock<IChapterRepository>()
                  .Setup(s => s.GetChapterByFileId(_chapterFile.Id))
                  .Returns(_chapters);
        }

        private void GivenMultiChapterFile()
        {
            _chapters = Builder<Chapter>
                .CreateListOfSize(2)
                .All()
                .With(e => e.SeriesId = _series.Id)
                .With(e => e.Monitored = true)
                .Build()
                .ToList();

            Mocker.GetMock<IChapterRepository>()
                  .Setup(s => s.GetChapterByFileId(_chapterFile.Id))
                  .Returns(_chapters);
        }

        [Test]
        public void should_set_ChapterFileId_to_zero()
        {
            GivenSingleChapterFile();

            Subject.Handle(new ChapterFileDeletedEvent(_chapterFile, DeleteMediaFileReason.MissingFromDisk));

            Mocker.GetMock<IChapterRepository>()
                .Verify(v => v.ClearFileId(It.IsAny<Chapter>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_update_each_chapter_for_file()
        {
            GivenMultiChapterFile();

            Subject.Handle(new ChapterFileDeletedEvent(_chapterFile, DeleteMediaFileReason.MissingFromDisk));

            Mocker.GetMock<IChapterRepository>()
                .Verify(v => v.ClearFileId(It.IsAny<Chapter>(), It.IsAny<bool>()), Times.Exactly(2));
        }

        [Test]
        public void should_set_monitored_to_false_if_autoUnmonitor_is_true_and_is_not_for_an_upgrade()
        {
            GivenSingleChapterFile();

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedChapters)
                  .Returns(true);

            Subject.Handle(new ChapterFileDeletedEvent(_chapterFile, DeleteMediaFileReason.MissingFromDisk));
            Subject.HandleAsync(new SeriesScannedEvent(_series, new List<string>()));

            Mocker.GetMock<IChapterRepository>()
                .Verify(v => v.SetMonitored(It.IsAny<IEnumerable<int>>(), false), Times.Once());
        }

        [Test]
        public void should_leave_monitored_if_autoUnmonitor_is_true_and_missing_chapter_is_replaced()
        {
            GivenSingleChapterFile();

            var newChapterFile = _chapterFile.JsonClone();
            newChapterFile.Id = 123;
            newChapterFile.Chapters = new LazyLoaded<List<Chapter>>(_chapters);

            Mocker.GetMock<IConfigService>()
                .SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedChapters)
                .Returns(true);

            Subject.Handle(new ChapterFileDeletedEvent(_chapterFile, DeleteMediaFileReason.MissingFromDisk));
            Subject.Handle(new ChapterFileAddedEvent(newChapterFile));
            Subject.HandleAsync(new SeriesScannedEvent(_series, new List<string>()));

            Mocker.GetMock<IChapterRepository>()
                .Verify(v => v.SetMonitored(It.IsAny<IEnumerable<int>>(), false), Times.Never());
        }

        [Test]
        public void should_leave_monitored_to_true_if_autoUnmonitor_is_false()
        {
            GivenSingleChapterFile();

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedChapters)
                  .Returns(false);

            Subject.Handle(new ChapterFileDeletedEvent(_chapterFile, DeleteMediaFileReason.Upgrade));

            Mocker.GetMock<IChapterRepository>()
                .Verify(v => v.ClearFileId(It.IsAny<Chapter>(), false), Times.Once());
        }

        [Test]
        public void should_leave_monitored_to_true_if_autoUnmonitor_is_true_and_is_for_an_upgrade()
        {
            GivenSingleChapterFile();

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedChapters)
                  .Returns(true);

            Subject.Handle(new ChapterFileDeletedEvent(_chapterFile, DeleteMediaFileReason.Upgrade));

            Mocker.GetMock<IChapterRepository>()
                .Verify(v => v.ClearFileId(It.IsAny<Chapter>(), false), Times.Once());
        }

        [Test]
        public void should_leave_monitored_to_true_if_autoUnmonitor_is_true_and_is_for_manual_override()
        {
            GivenSingleChapterFile();

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedChapters)
                  .Returns(true);

            Subject.Handle(new ChapterFileDeletedEvent(_chapterFile, DeleteMediaFileReason.ManualOverride));

            Mocker.GetMock<IChapterRepository>()
                  .Verify(v => v.ClearFileId(It.IsAny<Chapter>(), false), Times.Once());
        }
    }
}
