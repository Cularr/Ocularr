using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkCoverageFixture : CoreTest
    {
        private SeriesWorks _seriesWorks;
        private Dictionary<int, List<Work>> _fileWorks;
        private Work _volumeA;
        private Work _volumeB;
        private Work _chapter1;
        private Work _chapter2;
        private Work _chapter3;

        [SetUp]
        public void Setup()
        {
            _volumeA = GivenWork(1, WorkKind.Volume);
            _volumeB = GivenWork(2, WorkKind.Volume);
            _chapter1 = GivenWork(11, WorkKind.Chapter);
            _chapter2 = GivenWork(12, WorkKind.Chapter);
            _chapter3 = GivenWork(13, WorkKind.Chapter);

            _seriesWorks = new SeriesWorks
            {
                Works = new List<Work> { _volumeA, _volumeB, _chapter1, _chapter2, _chapter3 },
                Bindings = new List<WorkBinding>
                {
                    new WorkBinding { ParentWorkId = _volumeA.Id, ChildWorkId = _chapter1.Id },
                    new WorkBinding { ParentWorkId = _volumeA.Id, ChildWorkId = _chapter2.Id },
                    new WorkBinding { ParentWorkId = _volumeB.Id, ChildWorkId = _chapter1.Id },
                    new WorkBinding { ParentWorkId = _volumeB.Id, ChildWorkId = _chapter3.Id }
                }
            };

            _fileWorks = new Dictionary<int, List<Work>>();
        }

        private static Work GivenWork(int id, WorkKind kind)
        {
            return new Work { Id = id, Kind = kind, WorkFiles = new List<WorkFile>() };
        }

        private Work GivenPartialChapter(int id, Work chapter)
        {
            var partial = GivenWork(id, WorkKind.PartialChapter);
            _seriesWorks.Works.Add(partial);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = partial.Id });

            return partial;
        }

        private WorkFile GivenFile(int id, params Work[] works)
        {
            var file = new WorkFile { Id = id };

            foreach (var work in works)
            {
                work.FileState = WorkFileState.Direct;
                work.WorkFiles = new List<WorkFile> { file };
            }

            _fileWorks[id] = works.ToList();

            return file;
        }

        private WorkCoverage Build(SeriesWorks seriesWorks, params Work[] works)
        {
            return WorkCoverage.Build(works.ToList(), seriesWorks, f => _fileWorks.GetValueOrDefault(f.Id));
        }

        [Test]
        public void should_have_no_files_for_missing_chapter()
        {
            var coverage = Build(null, _chapter1);

            coverage.Units.Should().ContainSingle().Which.Work.Should().Be(_chapter1);
            coverage.AllFiles.Should().BeEmpty();
        }

        [Test]
        public void should_replace_own_file_of_chapter()
        {
            var file = GivenFile(100, _chapter1);

            var coverage = Build(null, _chapter1);

            coverage.Files.Should().Equal(file);
            coverage.BlockingFiles.Should().BeEmpty();
        }

        [Test]
        public void should_block_multi_chapter_file_when_release_covers_less()
        {
            var file = GivenFile(100, _chapter1, _chapter2);

            Build(null, _chapter1).BlockingFiles.Should().Equal(file);
            Build(null, _chapter1, _chapter2).Files.Should().Equal(file);
        }

        [Test]
        public void should_block_chapter_over_held_volume()
        {
            var file = GivenFile(100, _volumeA);
            _chapter1.FileState = WorkFileState.Indirect;

            var coverage = Build(_seriesWorks, _chapter1);

            coverage.BlockingFiles.Should().Equal(file);
            coverage.Files.Should().BeEmpty();
            coverage.Units.Single().Files.Should().Equal(file);
        }

        [Test]
        public void should_cover_chapter_files_with_volume_release()
        {
            var file1 = GivenFile(101, _chapter1);
            var file2 = GivenFile(102, _chapter2);
            _volumeA.FileState = WorkFileState.Indirect;

            var coverage = Build(_seriesWorks, _volumeA);

            coverage.Units.Select(u => u.Work).Should().BeEquivalentTo(new[] { _chapter1, _chapter2 });
            coverage.Files.Should().BeEquivalentTo(new[] { file1, file2 });
            coverage.BlockingFiles.Should().BeEmpty();
        }

        [Test]
        public void should_cover_partial_chapter_files_with_chapter_release()
        {
            var partial1 = GivenPartialChapter(131, _chapter3);
            var partial2 = GivenPartialChapter(132, _chapter3);
            var file1 = GivenFile(101, partial1);
            var file2 = GivenFile(102, partial2);
            _chapter3.FileState = WorkFileState.Indirect;

            var coverage = Build(_seriesWorks, _chapter3);

            coverage.Units.Should().ContainSingle().Which.Work.Should().Be(_chapter3);
            coverage.Units.Single().Files.Should().BeEquivalentTo(new[] { file1, file2 });
            coverage.Files.Should().BeEquivalentTo(new[] { file1, file2 });
            coverage.BlockingFiles.Should().BeEmpty();
        }

        [Test]
        public void should_keep_chapter_with_parts_and_its_split_files_in_volume_release()
        {
            var partial = GivenPartialChapter(131, _chapter3);
            var partialFile = GivenFile(101, partial);
            var splitFile = new WorkFile { Id = 102, IsSplitPart = true, SplitPart = 1 };
            _chapter3.FileState = WorkFileState.Partial;
            _chapter3.WorkFiles = new List<WorkFile> { splitFile };
            _fileWorks[splitFile.Id] = new List<Work> { _chapter3 };
            _volumeB.FileState = WorkFileState.Partial;

            var coverage = Build(_seriesWorks, _volumeB);

            coverage.Units.Select(u => u.Work).Should().BeEquivalentTo(new[] { _chapter1, _chapter3 });
            coverage.Files.Should().BeEquivalentTo(new[] { partialFile, splitFile });
        }

        [Test]
        public void should_replace_chapter_file_with_release_of_all_its_parts()
        {
            var partial1 = GivenPartialChapter(131, _chapter3);
            var partial2 = GivenPartialChapter(132, _chapter3);
            var file = GivenFile(100, _chapter3);
            partial1.FileState = WorkFileState.Indirect;
            partial2.FileState = WorkFileState.Indirect;

            var coverage = Build(_seriesWorks, partial1, partial2);

            coverage.Files.Should().Equal(file);
            coverage.BlockingFiles.Should().BeEmpty();
        }

        [Test]
        public void should_replace_incomplete_split_file_of_chapter_with_release_of_all_its_parts()
        {
            var partial1 = GivenPartialChapter(131, _chapter3);
            var partial2 = GivenPartialChapter(132, _chapter3);
            var splitFile = new WorkFile { Id = 102, IsSplitPart = true, SplitPart = 1 };
            _chapter3.FileState = WorkFileState.Partial;
            _chapter3.WorkFiles = new List<WorkFile> { splitFile };
            _fileWorks[splitFile.Id] = new List<Work> { _chapter3 };

            var coverage = Build(_seriesWorks, partial1, partial2);

            coverage.Files.Should().Equal(splitFile);
            coverage.BlockingFiles.Should().BeEmpty();
        }

        [Test]
        public void should_block_partial_chapter_over_held_volume()
        {
            var partial = GivenPartialChapter(131, _chapter3);
            var file = GivenFile(100, _volumeB);
            _chapter3.FileState = WorkFileState.Indirect;
            partial.FileState = WorkFileState.Indirect;

            var coverage = Build(_seriesWorks, partial);

            coverage.Units.Single().Files.Should().Equal(file);
            coverage.BlockingFiles.Should().Equal(file);
        }

        [Test]
        public void should_replace_held_volume_file_with_volume_release()
        {
            var file = GivenFile(100, _volumeA);
            _chapter1.FileState = WorkFileState.Indirect;
            _chapter2.FileState = WorkFileState.Indirect;

            var coverage = Build(_seriesWorks, _volumeA);

            coverage.Files.Should().Equal(file);
            coverage.Units.Should().OnlyContain(u => u.Files.Single() == file);
        }

        [Test]
        public void should_count_missing_chapters_of_partial_volume()
        {
            var file = GivenFile(101, _chapter1);
            _volumeA.FileState = WorkFileState.Partial;

            var coverage = Build(_seriesWorks, _volumeA);

            coverage.Units.Single(u => u.Work == _chapter1).Files.Should().Equal(file);
            coverage.Units.Single(u => u.Work == _chapter2).Files.Should().BeEmpty();
        }

        [Test]
        public void should_block_other_edition_volume_covering_more()
        {
            var file = GivenFile(100, _volumeB);
            _chapter1.FileState = WorkFileState.Indirect;
            _chapter3.FileState = WorkFileState.Indirect;

            var coverage = Build(_seriesWorks, _volumeA);

            coverage.BlockingFiles.Should().Equal(file);
        }

        [Test]
        public void should_use_volume_itself_when_it_has_no_bound_chapters()
        {
            var volume = GivenWork(3, WorkKind.Volume);
            var file = GivenFile(100, volume);

            var coverage = Build(_seriesWorks, volume);

            coverage.Units.Single().Work.Should().Be(volume);
            coverage.Files.Should().Equal(file);
        }

        [Test]
        public void should_block_chapter_with_own_file_over_held_volume()
        {
            var volumeFile = GivenFile(100, _volumeA);
            var chapterFile = GivenFile(101, _chapter1);

            var coverage = Build(_seriesWorks, _chapter1);

            coverage.Files.Should().Equal(chapterFile);
            coverage.BlockingFiles.Should().Equal(volumeFile);
        }

        [Test]
        public void should_compare_held_volume_when_chapters_also_have_files()
        {
            var volumeFile = GivenFile(100, _volumeA);
            GivenFile(101, _chapter1);
            GivenFile(102, _chapter2);

            var coverage = Build(_seriesWorks, _volumeA);

            coverage.Units.Should().OnlyContain(u => u.Files.Contains(volumeFile));
            coverage.BlockingFiles.Should().BeEmpty();
        }

        [Test]
        public void should_estimate_volume_pages_from_its_chapters()
        {
            _chapter1.PageCount = 20;

            _seriesWorks.GetExpectedPageCount(new[] { _volumeA }, 25).Should().Be(45);
        }

        [Test]
        public void should_estimate_chapter_pages_from_its_known_parts()
        {
            GivenPartialChapter(131, _chapter3).PageCount = 10;
            GivenPartialChapter(132, _chapter3).PageCount = 12;

            _seriesWorks.GetExpectedPageCount(new[] { _chapter3 }, 25).Should().Be(22);
            _seriesWorks.GetExpectedPageCount(new[] { _volumeB }, 25).Should().Be(47);
        }

        [Test]
        public void should_default_chapter_pages_when_parts_are_unknown()
        {
            GivenPartialChapter(131, _chapter3);
            GivenPartialChapter(132, _chapter3).PageCount = 12;

            _seriesWorks.GetExpectedPageCount(new[] { _volumeB }, 25).Should().Be(50);
            _seriesWorks.GetExpectedPageCount(new[] { _chapter3 }, 25).Should().Be(25);
        }

        [Test]
        public void should_prefer_volume_page_count_when_known()
        {
            _volumeA.PageCount = 180;

            _seriesWorks.GetExpectedPageCount(new[] { _volumeA }, 25).Should().Be(180);
        }

        [Test]
        public void should_default_pages_per_chapter_when_unknown()
        {
            _seriesWorks.GetExpectedPageCount(new[] { _chapter3 }, 0).Should().Be(SeriesWorks.DefaultPagesPerChapter);
        }

        [Test]
        public void should_not_cover_volume_with_one_of_its_chapters()
        {
            _seriesWorks.CoversAll(new[] { _chapter1 }, new[] { _volumeA }).Should().BeFalse();
        }

        [Test]
        public void should_cover_volume_with_all_of_its_chapters()
        {
            _seriesWorks.CoversAll(new[] { _chapter1, _chapter2 }, new[] { _volumeA }).Should().BeTrue();
        }

        [Test]
        public void should_cover_chapter_with_its_volume()
        {
            _seriesWorks.CoversAll(new[] { _volumeA }, new[] { _chapter2 }).Should().BeTrue();
        }

        [Test]
        public void should_overlap_volume_and_contained_chapter()
        {
            _seriesWorks.Overlaps(new[] { _volumeB }, new[] { _chapter3 }).Should().BeTrue();
        }

        [Test]
        public void should_not_overlap_volume_and_foreign_chapter()
        {
            _seriesWorks.Overlaps(new[] { _volumeB }, new[] { _chapter2 }).Should().BeFalse();
        }

        [Test]
        public void should_relate_chapter_to_its_volumes()
        {
            _seriesWorks.GetRelatedIds(new[] { _chapter1 }).Should().BeEquivalentTo(new[] { _chapter1.Id, _volumeA.Id, _volumeB.Id });
        }

        [Test]
        public void should_cover_grandchildren_through_box_set()
        {
            var box = GivenWork(3, WorkKind.Volume);
            _seriesWorks.Works.Add(box);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = box.Id, ChildWorkId = _volumeA.Id });
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = box.Id, ChildWorkId = _volumeB.Id });

            _seriesWorks.CoversAll(new[] { box }, new[] { _chapter2, _chapter3 }).Should().BeTrue();
        }

        [Test]
        public void should_cover_box_set_through_all_grandchildren()
        {
            var box = GivenWork(3, WorkKind.Volume);
            _seriesWorks.Works.Add(box);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = box.Id, ChildWorkId = _volumeA.Id });
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = box.Id, ChildWorkId = _volumeB.Id });

            _seriesWorks.CoversAll(new[] { _chapter1, _chapter2, _chapter3 }, new[] { box }).Should().BeTrue();
            _seriesWorks.CoversAll(new[] { _chapter1, _chapter2 }, new[] { box }).Should().BeFalse();
        }
    }
}
