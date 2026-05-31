using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class AlreadyImportedSpecificationFixture : CoreTest<AlreadyImportedSpecification>
    {
        private Series _series;
        private Work _chapter;
        private LocalWork _localWork;
        private DownloadClientItem _downloadClientItem;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Ordering = Order.Hierarchical)
                                     .With(s => s.Path = @"C:\Test\Series\30 Rock".AsOsAgnostic())
                                     .Build();

            _chapter = Builder<Work>.CreateNew()
                .With(e => e.VolumeNumber = 1)
                .With(e => e.FileState = WorkFileState.Direct)
                .With(e => e.ReleaseDateUtc = DateTime.UtcNow)
                .Build();

            _localWork = new LocalWork
            {
                Path = @"C:\Test\Unsorted\30 Rock\30.rock.v01c01.pdf".AsOsAgnostic(),
                Works = new List<Work> { _chapter },
                Series = _series
            };

            _downloadClientItem = Builder<DownloadClientItem>.CreateNew()
                .Build();
        }

        private void GivenHistory(List<ChapterHistory> history)
        {
            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByWorkId(It.IsAny<int>()))
                .Returns(history);
        }

        [Test]
        public void should_accepted_if_download_client_item_is_null()
        {
            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_chapter_does_not_have_file()
        {
            _chapter.FileState = WorkFileState.Missing;

            Subject.IsSatisfiedBy(_localWork, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_chapter_has_not_been_imported()
        {
            var history = Builder<ChapterHistory>.CreateListOfSize(1)
                .All()
                .With(h => h.WorkId = _chapter.Id)
                .With(h => h.EventType = ChapterHistoryEventType.Grabbed)
                .Build()
                .ToList();

            GivenHistory(history);

            Subject.IsSatisfiedBy(_localWork, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_chapter_was_grabbed_after_being_imported()
        {
            var history = Builder<ChapterHistory>.CreateListOfSize(3)
                .All()
                .With(h => h.WorkId = _chapter.Id)
                .TheFirst(1)
                .With(h => h.EventType = ChapterHistoryEventType.Grabbed)
                .With(h => h.Date = DateTime.UtcNow)
                .TheNext(1)
                .With(h => h.EventType = ChapterHistoryEventType.DownloadFolderImported)
                .With(h => h.Date = DateTime.UtcNow.AddDays(-1))
                .TheNext(1)
                .With(h => h.EventType = ChapterHistoryEventType.Grabbed)
                .With(h => h.Date = DateTime.UtcNow.AddDays(-2))
                .Build()
                .ToList();

            GivenHistory(history);

            Subject.IsSatisfiedBy(_localWork, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_if_chapter_imported_after_being_grabbed()
        {
            var history = Builder<ChapterHistory>.CreateListOfSize(2)
                .All()
                .With(h => h.WorkId = _chapter.Id)
                .TheFirst(1)
                .With(h => h.EventType = ChapterHistoryEventType.DownloadFolderImported)
                .With(h => h.Date = DateTime.UtcNow.AddDays(-1))
                .TheNext(1)
                .With(h => h.EventType = ChapterHistoryEventType.Grabbed)
                .With(h => h.Date = DateTime.UtcNow.AddDays(-2))
                .Build()
                .ToList();

            GivenHistory(history);

            Subject.IsSatisfiedBy(_localWork, _downloadClientItem).Accepted.Should().BeFalse();
        }
    }
}
