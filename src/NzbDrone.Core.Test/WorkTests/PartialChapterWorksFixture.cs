using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class PartialChapterWorksFixture : CoreTest<WorkService>
    {
        private Work _volume;
        private Work _chapter;
        private Work _partial1;
        private Work _partial2;
        private List<WorkBinding> _bindings;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<ISharedWorkNeighbourhood>(Mocker.Resolve<SharedWorkNeighbourhood>());
            Mocker.GetMock<IWorkLinkRepository>()
                  .Setup(s => s.GetSharingSeriesIds(It.IsAny<int>()))
                  .Returns<int>(id => new List<int> { id });

            Mocker.GetMock<IWorkBindingRepository>()
                  .Setup(s => s.GetByChildWorkIds(It.IsAny<List<int>>()))
                  .Returns(new List<WorkBinding>());

            Mocker.GetMock<IWorkBindingRepository>()
                  .Setup(s => s.GetByParentWorkIds(It.IsAny<List<int>>()))
                  .Returns(new List<WorkBinding>());

            _volume = new Work { Id = 1, SeriesId = 1, Kind = WorkKind.Volume, Number = 21 };
            _chapter = new Work { Id = 2, SeriesId = 1, Kind = WorkKind.Chapter, Number = 180 };
            _partial1 = new Work { Id = 3, SeriesId = 1, Kind = WorkKind.PartialChapter, Number = 180.1m };
            _partial2 = new Work { Id = 4, SeriesId = 1, Kind = WorkKind.PartialChapter, Number = 180.2m };

            _bindings = new List<WorkBinding>
            {
                new WorkBinding { SeriesId = 1, ParentWorkId = _volume.Id, ChildWorkId = _chapter.Id },
                new WorkBinding { SeriesId = 1, ParentWorkId = _chapter.Id, ChildWorkId = _partial1.Id },
                new WorkBinding { SeriesId = 1, ParentWorkId = _chapter.Id, ChildWorkId = _partial2.Id }
            };

            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.GetBySeriesId(1))
                  .Returns(new List<Work> { _volume, _chapter, _partial1, _partial2 });

            Mocker.GetMock<IWorkBindingRepository>()
                  .Setup(s => s.GetBySeriesId(1))
                  .Returns(_bindings);

            Mocker.GetMock<IWorkCollectionRepository>()
                  .Setup(s => s.GetBySeriesId(1))
                  .Returns(new List<WorkCollection>());

            Mocker.GetMock<IWorkCollectionMemberRepository>()
                  .Setup(s => s.GetBySeriesId(1))
                  .Returns(new List<WorkCollectionMember>());
        }

        private SeriesWorks GivenSeriesWorks()
        {
            return new SeriesWorks
            {
                Works = new List<Work> { _volume, _chapter, _partial1, _partial2 },
                Bindings = _bindings
            };
        }

        [Test]
        public void should_include_partial_chapters_in_volume_works()
        {
            Subject.GetVolumeWorks(1, _volume.Id).Should().BeEquivalentTo(new[] { _volume, _chapter, _partial1, _partial2 });
        }

        [Test]
        public void should_relate_partial_chapter_to_its_chapter_and_volume_but_not_siblings()
        {
            GivenSeriesWorks().GetRelatedIds(new[] { _partial1 }).Should().BeEquivalentTo(new[] { _partial1.Id, _chapter.Id, _volume.Id });
        }

        [Test]
        public void should_relate_volume_to_all_bound_works()
        {
            GivenSeriesWorks().GetRelatedIds(new[] { _volume }).Should().BeEquivalentTo(new[] { _volume.Id, _chapter.Id, _partial1.Id, _partial2.Id });
        }

        [Test]
        public void should_cover_chapter_part_files_of_chapter_for_missing_partial_chapters()
        {
            var file = new WorkFile { Id = 50, IsChapterPart = true, ChapterPart = 1 };
            _chapter.FileState = WorkFileState.Partial;
            _chapter.WorkFiles = new List<WorkFile> { file };
            _partial1.WorkFiles = new List<WorkFile>();
            _partial2.WorkFiles = new List<WorkFile>();

            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.GetByWorkFileId(file.Id))
                  .Returns(new List<Work> { _chapter });

            Subject.GetCoverage(new List<Work> { _partial1, _partial2 }).Files.Select(f => f.Id).Should().Equal(file.Id);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_cover_incomplete_chapter_part_file_of_chapter_held_through_its_parts(bool requestChapter)
        {
            var chapterPartFile = new WorkFile { Id = 50, IsChapterPart = true, ChapterPart = 1 };
            var partFile1 = new WorkFile { Id = 51 };
            var partFile2 = new WorkFile { Id = 52 };
            _chapter.FileState = WorkFileState.Indirect;
            _chapter.WorkFiles = new List<WorkFile> { chapterPartFile };
            _partial1.FileState = WorkFileState.Direct;
            _partial1.WorkFiles = new List<WorkFile> { partFile1 };
            _partial2.FileState = WorkFileState.Direct;
            _partial2.WorkFiles = new List<WorkFile> { partFile2 };

            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.GetByWorkFileId(chapterPartFile.Id))
                  .Returns(new List<Work> { _chapter });

            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.GetByWorkFileId(partFile1.Id))
                  .Returns(new List<Work> { _partial1 });

            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.GetByWorkFileId(partFile2.Id))
                  .Returns(new List<Work> { _partial2 });

            var works = requestChapter ? new List<Work> { _chapter } : new List<Work> { _partial1, _partial2 };

            Subject.GetCoverage(works).Files.Select(f => f.Id).Should().BeEquivalentTo(new[] { chapterPartFile.Id, partFile1.Id, partFile2.Id });
        }
    }
}
