using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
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
    public class MatchesGrabSpecificationFixture : CoreTest<MatchesGrabSpecification>
    {
        private Work _chapter1;
        private Work _chapter2;
        private Work _chapter3;
        private LocalWork _localWork;
        private DownloadClientItem _downloadClientItem;
        private SeriesWorks _seriesWorks;

        [SetUp]
        public void Setup()
        {
            _chapter1 = Builder<Work>.CreateNew()
                .With(e => e.Id = 1)
                .Build();

            _chapter2 = Builder<Work>.CreateNew()
                .With(e => e.Id = 2)
                .Build();

            _chapter3 = Builder<Work>.CreateNew()
                .With(e => e.Id = 3)
                .Build();

            _localWork = Builder<LocalWork>.CreateNew()
                                           .With(l => l.Path = @"C:\Test\Unsorted\Series.Title.S01E01.720p.HDTV-Ocularr\S01E05.mkv".AsOsAgnostic())
                                           .With(l => l.Works = new List<Work> { _chapter1 })
                                           .With(l => l.Release = null)
                                           .With(l => l.Series = new Series { Id = 1 })
                                           .Build();

            _downloadClientItem = Builder<DownloadClientItem>.CreateNew().Build();

            _seriesWorks = new SeriesWorks { Works = new List<Work> { _chapter1, _chapter2, _chapter3 } };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(_seriesWorks);
        }

        private void GivenHistoryForChapters(params Work[] chapters)
        {
            if (chapters.Empty())
            {
                return;
            }

            var grabbedHistories = Builder<WorkHistory>.CreateListOfSize(chapters.Length)
                .All()
                .With(h => h.EventType == WorkHistoryEventType.Grabbed)
                .BuildList();

            for (var i = 0; i < grabbedHistories.Count; i++)
            {
                grabbedHistories[i].WorkId = chapters[i].Id;
            }

            _localWork.Release = new GrabbedReleaseInfo(grabbedHistories);
        }

        [Test]
        public void should_be_accepted_for_existing_file()
        {
            _localWork.ExistingFile = true;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_no_download_client_item()
        {
            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_no_grabbed_release_info()
        {
            GivenHistoryForChapters();

            Subject.IsSatisfiedBy(_localWork, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_chapter_matches_single_grabbed_release_info()
        {
            GivenHistoryForChapters(_chapter1);

            Subject.IsSatisfiedBy(_localWork, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_chapter_is_in_multi_chapter_grabbed_release_info()
        {
            GivenHistoryForChapters(_chapter1, _chapter2);

            Subject.IsSatisfiedBy(_localWork, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_check_grab_with_series_works_of_the_import()
        {
            GivenHistoryForChapters(_chapter2);
            _localWork.SeriesWorks = new SeriesWorks { Works = new List<Work> { _chapter1, _chapter2, _chapter3 } };

            Subject.IsSatisfiedBy(_localWork, _downloadClientItem).Accepted.Should().BeFalse();

            Mocker.GetMock<IWorkService>().Verify(s => s.GetSeriesWorks(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_be_rejected_if_file_chapter_does_not_match_single_grabbed_release_info()
        {
            GivenHistoryForChapters(_chapter2);

            Subject.IsSatisfiedBy(_localWork, _downloadClientItem).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_chapter_is_not_in_multi_chapter_grabbed_release_info()
        {
            GivenHistoryForChapters(_chapter2, _chapter3);

            Subject.IsSatisfiedBy(_localWork, _downloadClientItem).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_accepted_if_chapter_is_bound_to_grabbed_volume()
        {
            var volume = new Work { Id = 10, Kind = WorkKind.Volume };
            _seriesWorks.Works.Add(volume);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = _chapter1.Id });

            GivenHistoryForChapters(volume);

            Subject.IsSatisfiedBy(_localWork, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_rejected_if_chapter_is_bound_to_other_volume()
        {
            var volume = new Work { Id = 10, Kind = WorkKind.Volume };
            _seriesWorks.Works.Add(volume);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = _chapter2.Id });

            GivenHistoryForChapters(volume);

            Subject.IsSatisfiedBy(_localWork, _downloadClientItem).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_accepted_if_volume_file_is_covered_by_grabbed_omnibus()
        {
            var omnibus = new Work { Id = 20, Kind = WorkKind.Volume };
            var volume = new Work { Id = 21, Kind = WorkKind.Volume };
            _seriesWorks.Works.Add(omnibus);
            _seriesWorks.Works.Add(volume);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = omnibus.Id, ChildWorkId = _chapter1.Id });
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = omnibus.Id, ChildWorkId = _chapter2.Id });
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = _chapter1.Id });

            _localWork.Works = new List<Work> { volume };

            GivenHistoryForChapters(omnibus);

            Subject.IsSatisfiedBy(_localWork, _downloadClientItem).Accepted.Should().BeTrue();
        }
    }
}
