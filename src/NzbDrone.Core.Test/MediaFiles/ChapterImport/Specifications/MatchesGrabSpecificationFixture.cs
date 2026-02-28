using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class MatchesGrabSpecificationFixture : CoreTest<MatchesGrabSpecification>
    {
        private Chapter _chapter1;
        private Chapter _chapter2;
        private Chapter _chapter3;
        private LocalChapter _localChapter;
        private DownloadClientItem _downloadClientItem;

        [SetUp]
        public void Setup()
        {
            _chapter1 = Builder<Chapter>.CreateNew()
                .With(e => e.Id = 1)
                .Build();

            _chapter2 = Builder<Chapter>.CreateNew()
                .With(e => e.Id = 2)
                .Build();

            _chapter3 = Builder<Chapter>.CreateNew()
                .With(e => e.Id = 3)
                .Build();

            _localChapter = Builder<LocalChapter>.CreateNew()
                                                 .With(l => l.Path = @"C:\Test\Unsorted\Series.Title.S01E01.720p.HDTV-Sonarr\S01E05.mkv".AsOsAgnostic())
                                                 .With(l => l.Chapters = new List<Chapter> { _chapter1 })
                                                 .With(l => l.Release = null)
                                                 .Build();

            _downloadClientItem = Builder<DownloadClientItem>.CreateNew().Build();
        }

        private void GivenHistoryForChapters(params Chapter[] chapters)
        {
            if (chapters.Empty())
            {
                return;
            }

            var grabbedHistories = Builder<ChapterHistory>.CreateListOfSize(chapters.Length)
                .All()
                .With(h => h.EventType == ChapterHistoryEventType.Grabbed)
                .BuildList();

            for (var i = 0; i < grabbedHistories.Count; i++)
            {
                grabbedHistories[i].ChapterId = chapters[i].Id;
            }

            _localChapter.Release = new GrabbedReleaseInfo(grabbedHistories);
        }

        [Test]
        public void should_be_accepted_for_existing_file()
        {
            _localChapter.ExistingFile = true;

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_no_download_client_item()
        {
            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_no_grabbed_release_info()
        {
            GivenHistoryForChapters();

            Subject.IsSatisfiedBy(_localChapter, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_chapter_matches_single_grabbed_release_info()
        {
            GivenHistoryForChapters(_chapter1);

            Subject.IsSatisfiedBy(_localChapter, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_chapter_is_in_multi_chapter_grabbed_release_info()
        {
            GivenHistoryForChapters(_chapter1, _chapter2);

            Subject.IsSatisfiedBy(_localChapter, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_rejected_if_file_chapter_does_not_match_single_grabbed_release_info()
        {
            GivenHistoryForChapters(_chapter2);

            Subject.IsSatisfiedBy(_localChapter, _downloadClientItem).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_chapter_is_not_in_multi_chapter_grabbed_release_info()
        {
            GivenHistoryForChapters(_chapter2, _chapter3);

            Subject.IsSatisfiedBy(_localChapter, _downloadClientItem).Accepted.Should().BeFalse();
        }
    }
}
