using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkCoverageEditionFixture : WorkCoverageTestBase
    {
        private SeriesWorks _seriesWorks;
        private Work _volume;
        private Work _otherEditionVolume;
        private Work _chapter1;
        private Work _chapter2;

        [SetUp]
        public void Setup()
        {
            _volume = GivenWork(1, WorkKind.Volume);
            _otherEditionVolume = GivenWork(2, WorkKind.Volume);
            _chapter1 = GivenWork(11, WorkKind.Chapter);
            _chapter2 = GivenWork(12, WorkKind.Chapter);

            _seriesWorks = new SeriesWorks
            {
                Works = new List<Work> { _volume, _otherEditionVolume, _chapter1, _chapter2 },
                Bindings = new List<WorkBinding>
                {
                    new WorkBinding { ParentWorkId = _volume.Id, ChildWorkId = _chapter1.Id },
                    new WorkBinding { ParentWorkId = _volume.Id, ChildWorkId = _chapter2.Id },
                    new WorkBinding { ParentWorkId = _otherEditionVolume.Id, ChildWorkId = _chapter1.Id },
                    new WorkBinding { ParentWorkId = _otherEditionVolume.Id, ChildWorkId = _chapter2.Id }
                }
            };
        }

        [Test]
        public void should_not_replace_other_edition_volume_file_with_volume_release()
        {
            GivenFile(100, _otherEditionVolume);
            _chapter1.FileState = WorkFileState.Indirect;
            _chapter2.FileState = WorkFileState.Indirect;

            var coverage = Build(_seriesWorks, _volume);

            coverage.AllFiles.Should().BeEmpty();
            coverage.Units.Should().OnlyContain(u => u.Files.Empty());
        }

        [Test]
        public void should_not_replace_other_edition_volume_file_also_linked_to_shared_chapter()
        {
            GivenFile(100, _otherEditionVolume, _chapter1);
            _chapter2.FileState = WorkFileState.Indirect;

            var coverage = Build(_seriesWorks, _volume);

            coverage.AllFiles.Should().BeEmpty();
        }

        [Test]
        public void should_not_replace_other_edition_pack_through_loose_chapter_of_the_release()
        {
            var loose = GivenWork(13, WorkKind.Chapter);
            _seriesWorks.Works.Add(loose);
            GivenFile(100, _otherEditionVolume, loose);
            _chapter1.FileState = WorkFileState.Indirect;
            _chapter2.FileState = WorkFileState.Indirect;

            var coverage = Build(_seriesWorks, _volume, loose);

            coverage.AllFiles.Should().BeEmpty();
            coverage.SubjectFiles.Should().BeEmpty();
        }

        [Test]
        public void should_keep_own_files_of_the_release_works_as_subject_files()
        {
            var file = GivenFile(100, _chapter1);

            var coverage = Build(_seriesWorks, _chapter1);

            coverage.SubjectFiles.Should().Equal(file);
        }

        [Test]
        public void should_not_offer_other_edition_pack_as_part_file()
        {
            var part = GivenWork(14, WorkKind.PartialChapter);
            _seriesWorks.Works.Add(part);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = _chapter1.Id, ChildWorkId = part.Id });
            GivenFile(100, _otherEditionVolume, part);
            GivenFile(101, _chapter1);

            var coverage = Build(_seriesWorks, _volume);

            coverage.Units.Single(u => u.Work == _chapter1).PartFiles.Should().BeEmpty();
        }

        [Test]
        public void should_not_count_other_edition_pack_as_overlapping_part_file()
        {
            var part = GivenWork(14, WorkKind.PartialChapter);
            _seriesWorks.Works.Add(part);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = _chapter1.Id, ChildWorkId = part.Id });
            var partFile = GivenFile(101, part);
            var packFile = new WorkFile { Id = 100 };
            FileWorks[100] = new List<Work> { _otherEditionVolume, part };
            part.WorkFiles = new List<WorkFile> { partFile, packFile };
            _chapter1.FileState = WorkFileState.Partial;

            var coverage = Build(_seriesWorks, _volume);

            coverage.Units.Single(u => u.Work == _chapter1).HasOverlappingPartFiles.Should().BeFalse();
        }

        [Test]
        public void should_keep_multi_volume_archive_of_the_same_edition()
        {
            var nextVolume = GivenWork(4, WorkKind.Volume);
            _seriesWorks.Works.Add(nextVolume);
            _seriesWorks.Collections = new List<WorkCollection> { new WorkCollection { Id = 1 }, new WorkCollection { Id = 2 } };
            _seriesWorks.Members = new List<WorkCollectionMember>
            {
                new WorkCollectionMember { CollectionId = 1, WorkId = _volume.Id },
                new WorkCollectionMember { CollectionId = 1, WorkId = nextVolume.Id },
                new WorkCollectionMember { CollectionId = 2, WorkId = _otherEditionVolume.Id }
            };
            var file = GivenFile(100, _volume, nextVolume);
            _chapter1.FileState = WorkFileState.Indirect;
            _chapter2.FileState = WorkFileState.Indirect;

            var coverage = Build(_seriesWorks, _volume);

            coverage.AllFiles.Should().Equal(file);
        }

        [Test]
        public void should_not_replace_volume_of_edition_that_only_another_pack_volume_shares()
        {
            var paperback = GivenWork(4, WorkKind.Volume);
            var paperbackNext = GivenWork(5, WorkKind.Volume);
            var chapter3 = GivenWork(13, WorkKind.Chapter);
            _seriesWorks.Works.AddRange(new[] { paperback, paperbackNext, chapter3 });
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = paperback.Id, ChildWorkId = _chapter1.Id });
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = paperback.Id, ChildWorkId = _chapter2.Id });
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = paperbackNext.Id, ChildWorkId = chapter3.Id });
            _seriesWorks.Members = new List<WorkCollectionMember>
            {
                new WorkCollectionMember { CollectionId = 1, WorkId = _volume.Id },
                new WorkCollectionMember { CollectionId = 2, WorkId = paperback.Id },
                new WorkCollectionMember { CollectionId = 2, WorkId = paperbackNext.Id }
            };
            GivenFile(100, paperback);
            _chapter1.FileState = WorkFileState.Indirect;
            _chapter2.FileState = WorkFileState.Indirect;

            var coverage = Build(_seriesWorks, _volume, paperbackNext);

            coverage.AllFiles.Should().BeEmpty();
        }

        [Test]
        public void should_look_up_works_of_each_file_once()
        {
            GivenFile(100, _otherEditionVolume);
            _chapter1.FileState = WorkFileState.Indirect;
            _chapter2.FileState = WorkFileState.Indirect;
            var lookups = 0;

            WorkCoverage.Build(new List<Work> { _volume }, _seriesWorks, f =>
            {
                lookups++;
                return FileWorks.GetValueOrDefault(f.Id);
            });

            lookups.Should().Be(1);
        }

        [Test]
        public void should_replace_chapter_files_but_not_other_edition_volume_file()
        {
            GivenFile(100, _otherEditionVolume);
            var file1 = GivenFile(101, _chapter1);
            var file2 = GivenFile(102, _chapter2);

            var coverage = Build(_seriesWorks, _volume);

            coverage.Files.Should().BeEquivalentTo(new[] { file1, file2 });
            coverage.BlockingFiles.Should().BeEmpty();
        }

        [Test]
        public void should_list_volume_files_of_both_editions_for_chapter()
        {
            var file = GivenFile(100, _volume);
            var otherFile = GivenFile(101, _otherEditionVolume);
            _chapter1.FileState = WorkFileState.Indirect;

            var coverage = Build(_seriesWorks, _chapter1);

            coverage.Units.Single().Files.Should().BeEquivalentTo(new[] { file, otherFile });
        }

        [Test]
        public void should_keep_box_set_file_containing_the_volume()
        {
            var box = GivenWork(3, WorkKind.Volume);
            _seriesWorks.Works.Add(box);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = box.Id, ChildWorkId = _volume.Id });
            var file = GivenFile(100, box);
            _volume.FileState = WorkFileState.Indirect;
            _chapter1.FileState = WorkFileState.Indirect;
            _chapter2.FileState = WorkFileState.Indirect;

            var coverage = Build(_seriesWorks, _volume);

            coverage.AllFiles.Should().Equal(file);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void should_never_replace_other_edition_volume_file_monitored_or_not(bool monitored)
        {
            _seriesWorks.Collections = new List<WorkCollection> { new WorkCollection { Id = 1, Monitored = true }, new WorkCollection { Id = 2, Monitored = monitored } };
            _seriesWorks.Members = new List<WorkCollectionMember>
            {
                new WorkCollectionMember { CollectionId = 1, WorkId = _volume.Id },
                new WorkCollectionMember { CollectionId = 2, WorkId = _otherEditionVolume.Id }
            };
            GivenFile(100, _otherEditionVolume);
            _chapter1.FileState = WorkFileState.Indirect;
            _chapter2.FileState = WorkFileState.Indirect;

            var coverage = Build(_seriesWorks, _volume);

            coverage.AllFiles.Should().BeEmpty();
        }

        [Test]
        public void should_only_replace_file_of_own_edition_when_both_editions_have_one()
        {
            _seriesWorks.Collections = new List<WorkCollection> { new WorkCollection { Id = 1, Monitored = true }, new WorkCollection { Id = 2, Monitored = false } };
            _seriesWorks.Members = new List<WorkCollectionMember>
            {
                new WorkCollectionMember { CollectionId = 1, WorkId = _volume.Id },
                new WorkCollectionMember { CollectionId = 2, WorkId = _otherEditionVolume.Id }
            };
            var own = GivenFile(100, _volume);
            GivenFile(101, _otherEditionVolume);

            var coverage = Build(_seriesWorks, _volume);

            coverage.AllFiles.Should().Equal(own);
        }

        [TestCase(false, 1)]
        [TestCase(true, 0)]
        public void should_count_unmonitored_edition_file_for_release_only_while_target_volume_has_no_file(bool monitored, int expected)
        {
            _seriesWorks.Collections = new List<WorkCollection> { new WorkCollection { Id = 1, Monitored = true }, new WorkCollection { Id = 2, Monitored = monitored } };
            _seriesWorks.Members = new List<WorkCollectionMember>
            {
                new WorkCollectionMember { CollectionId = 1, WorkId = _volume.Id },
                new WorkCollectionMember { CollectionId = 2, WorkId = _otherEditionVolume.Id }
            };
            GivenFile(100, _otherEditionVolume);
            _chapter1.FileState = WorkFileState.Indirect;
            _chapter2.FileState = WorkFileState.Indirect;

            WorkCoverage.Build(new List<Work> { _volume }, _seriesWorks, f => FileWorks.GetValueOrDefault(f.Id), true).AllFiles.Should().HaveCount(expected);
        }

        [Test]
        public void should_not_count_unmonitored_edition_file_for_release_when_target_volume_has_a_file()
        {
            _seriesWorks.Collections = new List<WorkCollection> { new WorkCollection { Id = 1, Monitored = true }, new WorkCollection { Id = 2, Monitored = false } };
            _seriesWorks.Members = new List<WorkCollectionMember>
            {
                new WorkCollectionMember { CollectionId = 1, WorkId = _volume.Id },
                new WorkCollectionMember { CollectionId = 2, WorkId = _otherEditionVolume.Id }
            };
            var own = GivenFile(100, _volume);
            GivenFile(101, _otherEditionVolume);

            WorkCoverage.Build(new List<Work> { _volume }, _seriesWorks, f => FileWorks.GetValueOrDefault(f.Id), true).AllFiles.Should().Equal(own);
        }
    }
}
