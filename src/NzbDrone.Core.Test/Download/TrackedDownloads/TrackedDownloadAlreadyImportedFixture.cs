using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.History;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Download.TrackedDownloads
{
    [TestFixture]
    public class TrackedDownloadAlreadyImportedFixture : CoreTest<TrackedDownloadAlreadyImported>
    {
        private List<Work> _chapters;
        private TrackedDownload _trackedDownload;
        private List<ChapterHistory> _historyItems;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(new SeriesWorks());

            _chapters = new List<Work>();

            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                .With(r => r.Works = _chapters)
                                                .Build();

            var downloadItem = Builder<DownloadClientItem>.CreateNew()
                                                         .Build();

            _trackedDownload = Builder<TrackedDownload>.CreateNew()
                                                       .With(t => t.RemoteWork = remoteWork)
                                                       .With(t => t.DownloadItem = downloadItem)
                                                       .Build();

            _historyItems = new List<ChapterHistory>();
        }

        public void GivenChapters(int count)
        {
            _chapters.AddRange(Builder<Work>.CreateListOfSize(count)
                                            .BuildList());
        }

        public void GivenHistoryForChapter(Work chapter, params ChapterHistoryEventType[] eventTypes)
        {
            foreach (var eventType in eventTypes)
            {
                _historyItems.Add(
                    Builder<ChapterHistory>.CreateNew()
                                            .With(h => h.WorkId = chapter.Id)
                                            .With(h => h.EventType = eventType)
                                            .Build());
            }
        }

        [Test]
        public void should_return_false_if_there_is_no_history()
        {
            GivenChapters(1);

            Subject.IsImported(_trackedDownload, _historyItems)
                   .Should()
                   .BeFalse();
        }

        [Test]
        public void should_return_false_if_single_chapter_download_is_not_imported()
        {
            GivenChapters(1);

            GivenHistoryForChapter(_chapters[0], ChapterHistoryEventType.Grabbed);

            Subject.IsImported(_trackedDownload, _historyItems)
                   .Should()
                   .BeFalse();
        }

        [Test]
        public void should_return_false_if_no_chapter_in_multi_chapter_download_is_imported()
        {
            GivenChapters(2);

            GivenHistoryForChapter(_chapters[0], ChapterHistoryEventType.Grabbed);
            GivenHistoryForChapter(_chapters[1], ChapterHistoryEventType.Grabbed);

            Subject.IsImported(_trackedDownload, _historyItems)
                   .Should()
                   .BeFalse();
        }

        [Test]
        public void should_should_return_false_if_only_one_chapter_in_multi_chapter_download_is_imported()
        {
            GivenChapters(2);

            GivenHistoryForChapter(_chapters[0], ChapterHistoryEventType.DownloadFolderImported, ChapterHistoryEventType.Grabbed);
            GivenHistoryForChapter(_chapters[1], ChapterHistoryEventType.Grabbed);

            Subject.IsImported(_trackedDownload, _historyItems)
                   .Should()
                   .BeFalse();
        }

        [Test]
        public void should_return_true_if_single_chapter_download_is_imported()
        {
            GivenChapters(1);

            GivenHistoryForChapter(_chapters[0], ChapterHistoryEventType.DownloadFolderImported, ChapterHistoryEventType.Grabbed);

            Subject.IsImported(_trackedDownload, _historyItems)
                   .Should()
                   .BeTrue();
        }

        [Test]
        public void should_return_true_if_multi_chapter_download_is_imported()
        {
            GivenChapters(2);

            GivenHistoryForChapter(_chapters[0], ChapterHistoryEventType.DownloadFolderImported, ChapterHistoryEventType.Grabbed);
            GivenHistoryForChapter(_chapters[1], ChapterHistoryEventType.DownloadFolderImported, ChapterHistoryEventType.Grabbed);

            Subject.IsImported(_trackedDownload, _historyItems)
                   .Should()
                   .BeTrue();
        }

        [Test]
        public void should_return_true_if_imported_chapter_is_partial_split()
        {
            GivenChapters(1);
            _chapters[0].Kind = WorkKind.Chapter;
            _chapters[0].FileState = WorkFileState.Partial;

            var seriesWorks = new SeriesWorks();
            seriesWorks.Works.Add(_chapters[0]);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(seriesWorks);

            GivenHistoryForChapter(_chapters[0], ChapterHistoryEventType.DownloadFolderImported, ChapterHistoryEventType.Grabbed);

            Subject.IsImported(_trackedDownload, _historyItems)
                   .Should()
                   .BeTrue();
        }
    }
}
