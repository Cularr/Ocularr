using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.WorkTests;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class NoPageLossSpecificationFixture : CoreTest<NoPageLossSpecification>
    {
        private LocalWork _localWork;
        private WorkFile _existing;

        [SetUp]
        public void Setup()
        {
            Mocker.GivenOwnFileCoverage();

            _existing = new WorkFile { Id = 1, MediaInfo = new ComicMediaInfoModel { PageCount = 24 } };

            _localWork = new LocalWork
            {
                Path = "/downloads/Test Manga c001.cbz",
                Series = new Series(),
                MediaInfo = new ComicMediaInfoModel { PageCount = 24 },
                Works = new List<Work>
                {
                    new Work { Id = 1, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { _existing } }
                }
            };
        }

        [TestCase(24)]
        [TestCase(22)]
        [TestCase(30)]
        public void should_accept_when_pages_are_kept(int pages)
        {
            _localWork.MediaInfo.PageCount = pages;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_upgrade_loses_pages()
        {
            _localWork.MediaInfo.PageCount = 12;

            var decision = Subject.IsSatisfiedBy(_localWork, null);

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(ImportRejectionReason.FewerPages);
        }

        [Test]
        public void should_accept_when_pages_match_upstream_count()
        {
            _existing.MediaInfo.PageCount = 30;
            _localWork.Works[0].PageCount = 24;
            _localWork.MediaInfo.PageCount = 24;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_below_upstream_count_and_existing_file()
        {
            _localWork.Works[0].PageCount = 24;
            _localWork.MediaInfo.PageCount = 12;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_when_no_existing_file()
        {
            _localWork.Works[0].FileState = WorkFileState.Missing;
            _localWork.Works[0].WorkFiles = new List<WorkFile>();
            _localWork.MediaInfo.PageCount = 12;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_page_count_is_unknown()
        {
            _existing.MediaInfo = null;
            _localWork.MediaInfo.PageCount = 12;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_webtoon_with_different_page_slicing()
        {
            _existing.MediaInfo.IsWebtoon = true;
            _localWork.MediaInfo.PageCount = 6;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_combined_release_loses_pages()
        {
            GivenCombinedRelease();
            _localWork.MediaInfo.PageCount = 24;

            var decision = Subject.IsSatisfiedBy(_localWork, null);

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(ImportRejectionReason.FewerPages);
        }

        [Test]
        public void should_accept_when_combined_release_keeps_pages()
        {
            GivenCombinedRelease();
            _localWork.MediaInfo.PageCount = 44;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_compare_when_existing_file_covers_other_works()
        {
            var outside = new Work { Id = 9, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { _existing } };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns<List<Work>>(works => WorkCoverage.Build(works, null, f => works.Append(outside).Where(w => w.WorkFiles.Value.Contains(f)).ToList()));

            _localWork.MediaInfo.PageCount = 12;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_compare_when_a_work_has_several_files()
        {
            _localWork.Works[0].WorkFiles = new List<WorkFile> { _existing, new WorkFile { Id = 2, MediaInfo = new ComicMediaInfoModel { PageCount = 24 } } };
            _localWork.MediaInfo.PageCount = 12;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_chapter_release_that_loses_pages_of_its_part_files()
        {
            GivenChapterWithTwoParts(null);

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_not_compare_when_chapter_file_overlaps_its_part_files()
        {
            GivenChapterWithTwoParts(new WorkFile { Id = 10, IsChapterPart = true, ChapterPart = 1, MediaInfo = new ComicMediaInfoModel { PageCount = 20 } });
            _localWork.MediaInfo.PageCount = 40;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_compare_when_volume_file_overlaps_part_files()
        {
            var volumeFile = new WorkFile { Id = 20, MediaInfo = new ComicMediaInfoModel { PageCount = 100 } };
            var volume = new Work { Id = 20, Kind = WorkKind.Volume, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { volumeFile } };
            var chapter = new Work { Id = 10, Kind = WorkKind.Chapter, FileState = WorkFileState.Indirect, WorkFiles = new List<WorkFile>() };
            var part = new Work { Id = 11, Kind = WorkKind.PartialChapter, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { new WorkFile { Id = 11, MediaInfo = new ComicMediaInfoModel { PageCount = 20 } } } };
            var seriesWorks = new SeriesWorks { Works = new List<Work> { volume, chapter, part } };
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = chapter.Id });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = part.Id });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns<List<Work>>(works => WorkCoverage.Build(works, seriesWorks, f => new List<Work> { f.Id == 20 ? volume : part }));

            _localWork.Works = new List<Work> { volume };
            _localWork.MediaInfo.PageCount = 100;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_compare_when_part_files_overlap()
        {
            var bothParts = new WorkFile { Id = 30, MediaInfo = new ComicMediaInfoModel { PageCount = 40 } };
            var secondPart = new WorkFile { Id = 31, MediaInfo = new ComicMediaInfoModel { PageCount = 20 } };
            var chapter = new Work { Id = 10, Kind = WorkKind.Chapter, FileState = WorkFileState.Indirect, WorkFiles = new List<WorkFile>() };
            var part1 = new Work { Id = 11, Kind = WorkKind.PartialChapter, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { bothParts } };
            var part2 = new Work { Id = 12, Kind = WorkKind.PartialChapter, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { bothParts, secondPart } };
            var seriesWorks = new SeriesWorks { Works = new List<Work> { chapter, part1, part2 } };
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = part1.Id });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = part2.Id });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns<List<Work>>(works => WorkCoverage.Build(works, seriesWorks, f => f.Id == 30 ? new List<Work> { part1, part2 } : new List<Work> { part2 }));

            _localWork.Works = new List<Work> { chapter };
            _localWork.MediaInfo.PageCount = 40;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        private void GivenChapterWithTwoParts(WorkFile chapterFile)
        {
            var chapter = new Work { Id = 10, Kind = WorkKind.Chapter, FileState = WorkFileState.Indirect, WorkFiles = chapterFile == null ? new List<WorkFile>() : new List<WorkFile> { chapterFile } };
            var part1 = new Work { Id = 11, Kind = WorkKind.PartialChapter, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { new WorkFile { Id = 11, MediaInfo = new ComicMediaInfoModel { PageCount = 20 } } } };
            var part2 = new Work { Id = 12, Kind = WorkKind.PartialChapter, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { new WorkFile { Id = 12, MediaInfo = new ComicMediaInfoModel { PageCount = 20 } } } };
            var seriesWorks = new SeriesWorks { Works = new List<Work> { chapter, part1, part2 } };
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = part1.Id });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = part2.Id });
            var fileWorks = new Dictionary<int, Work> { [10] = chapter, [11] = part1, [12] = part2 };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns<List<Work>>(works => WorkCoverage.Build(works, seriesWorks, f => new List<Work> { fileWorks[f.Id] }));

            _localWork.Works = new List<Work> { chapter };
        }

        private void GivenCombinedRelease()
        {
            _localWork.Works.Add(new Work { Id = 2, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { _existing } });
            _localWork.Works.Add(new Work { Id = 3, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { new WorkFile { Id = 2, MediaInfo = new ComicMediaInfoModel { PageCount = 20 } } } });
        }
    }
}
