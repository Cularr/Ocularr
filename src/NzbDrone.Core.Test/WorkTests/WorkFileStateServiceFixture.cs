using System;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Core.Works.Events;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkFileStateServiceFixture : DbTest<WorkFileStateService, Work>
    {
        private Work _volume1;
        private Work _volume2;
        private Work _omnibus;
        private Work _chapter1;
        private Work _chapter2;
        private Work _chapter3;
        private Work _chapter4;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IWorkRepository>(Mocker.Resolve<WorkRepository>());
            Mocker.SetConstant<IWorkBindingRepository>(Mocker.Resolve<WorkBindingRepository>());
            Mocker.SetConstant<IWorkFileWorkRepository>(Mocker.Resolve<WorkFileWorkRepository>());
            Mocker.SetConstant<IMediaFileRepository>(Mocker.Resolve<MediaFileRepository>());
            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());

            _volume1 = GivenWork(WorkKind.Volume, 1m);
            _volume2 = GivenWork(WorkKind.Volume, 2m);
            _omnibus = GivenWork(WorkKind.Volume, 1m);
            _chapter1 = GivenWork(WorkKind.Chapter, 1m);
            _chapter2 = GivenWork(WorkKind.Chapter, 2m);
            _chapter3 = GivenWork(WorkKind.Chapter, 3m);
            _chapter4 = GivenWork(WorkKind.Chapter, 4m);

            GivenBinding(_volume1, _chapter1, _chapter2);
            GivenBinding(_volume2, _chapter3, _chapter4);
            GivenBinding(_omnibus, _chapter1, _chapter2, _chapter3, _chapter4);
        }

        private Work GivenWork(WorkKind kind, decimal number)
        {
            return Db.Insert(new Work { SeriesId = 1, ForeignWorkId = Guid.NewGuid(), Kind = kind, Number = number });
        }

        private void GivenBinding(Work parent, params Work[] children)
        {
            foreach (var child in children)
            {
                Db.Insert(new WorkBinding { SeriesId = 1, ParentWorkId = parent.Id, ChildWorkId = child.Id });
            }
        }

        private void GivenFile(params Work[] works)
        {
            GivenSplitFile(null, null, works);
        }

        private void GivenSplitFile(int? part, int? total, params Work[] works)
        {
            var file = Db.Insert(new WorkFile { SeriesId = 1, Quality = new QualityModel(), Languages = new(), RelativePath = Guid.NewGuid().ToString(), IsSplitPart = part.HasValue, SplitPart = part, SplitTotal = total });

            foreach (var work in works)
            {
                Db.Insert(new WorkFileWork { WorkFileId = file.Id, WorkId = work.Id });
            }
        }

        private WorkFileState StateOf(Work work)
        {
            return Db.All<Work>().Single(w => w.Id == work.Id).FileState;
        }

        [Test]
        public void should_mark_all_missing_without_files()
        {
            Subject.Recalculate(1);

            Db.All<Work>().Should().OnlyContain(w => w.FileState == WorkFileState.Missing);
        }

        [Test]
        public void should_mark_bound_chapters_indirect_from_volume_file()
        {
            GivenFile(_volume1);

            Subject.Recalculate(1);

            StateOf(_volume1).Should().Be(WorkFileState.Direct);
            StateOf(_chapter1).Should().Be(WorkFileState.Indirect);
            StateOf(_chapter2).Should().Be(WorkFileState.Indirect);
            StateOf(_chapter3).Should().Be(WorkFileState.Missing);
            StateOf(_omnibus).Should().Be(WorkFileState.Partial);
        }

        [Test]
        public void should_mark_chapter_and_volume_partial_when_one_part_has_a_file()
        {
            var part1 = GivenWork(WorkKind.PartialChapter, 3.1m);
            var part2 = GivenWork(WorkKind.PartialChapter, 3.2m);
            GivenBinding(_chapter3, part1, part2);
            GivenFile(part1);

            Subject.Recalculate(1);

            StateOf(part1).Should().Be(WorkFileState.Direct);
            StateOf(part2).Should().Be(WorkFileState.Missing);
            StateOf(_chapter3).Should().Be(WorkFileState.Partial);
            StateOf(_volume2).Should().Be(WorkFileState.Partial);
        }

        [Test]
        public void should_mark_chapter_indirect_when_all_parts_have_files_beside_incomplete_split_file()
        {
            var part1 = GivenWork(WorkKind.PartialChapter, 3.1m);
            var part2 = GivenWork(WorkKind.PartialChapter, 3.2m);
            GivenBinding(_chapter3, part1, part2);
            GivenFile(part1);
            GivenFile(part2);
            GivenSplitFile(1, 2, _chapter3);

            Subject.Recalculate(1);

            StateOf(_chapter3).Should().Be(WorkFileState.Indirect);
        }

        [Test]
        public void should_mark_volume_indirect_when_all_chapters_have_files()
        {
            GivenFile(_chapter3);
            GivenFile(_chapter4);

            Subject.Recalculate(1);

            StateOf(_volume2).Should().Be(WorkFileState.Indirect);
            StateOf(_volume1).Should().Be(WorkFileState.Missing);
            StateOf(_omnibus).Should().Be(WorkFileState.Partial);
        }

        [Test]
        public void should_cover_other_edition_through_shared_chapters()
        {
            GivenFile(_omnibus);

            Subject.Recalculate(1);

            StateOf(_omnibus).Should().Be(WorkFileState.Direct);
            StateOf(_chapter4).Should().Be(WorkFileState.Indirect);
            StateOf(_volume1).Should().Be(WorkFileState.Indirect);
            StateOf(_volume2).Should().Be(WorkFileState.Indirect);
        }

        [Test]
        public void should_reset_state_when_file_link_is_gone()
        {
            GivenFile(_volume1);
            Subject.Recalculate(1);

            Db.Delete(Db.All<WorkFileWork>().Single());
            Subject.Recalculate(1);

            StateOf(_volume1).Should().Be(WorkFileState.Missing);
            StateOf(_chapter1).Should().Be(WorkFileState.Missing);
        }

        [Test]
        public void should_keep_unbound_work_direct_only_for_own_file()
        {
            var chapter5 = GivenWork(WorkKind.Chapter, 5m);
            GivenFile(chapter5);

            Subject.Recalculate(1);

            StateOf(chapter5).Should().Be(WorkFileState.Direct);
            StateOf(_omnibus).Should().Be(WorkFileState.Missing);
        }

        [Test]
        public void should_keep_chapter_partial_until_all_split_parts_exist()
        {
            GivenSplitFile(1, 2, _chapter1);

            Subject.Recalculate(1);

            StateOf(_chapter1).Should().Be(WorkFileState.Partial);
            StateOf(_volume1).Should().Be(WorkFileState.Missing);
        }

        [Test]
        public void should_mark_chapter_direct_when_all_split_parts_exist()
        {
            GivenSplitFile(1, 2, _chapter1);
            GivenSplitFile(2, 2, _chapter1);

            Subject.Recalculate(1);

            StateOf(_chapter1).Should().Be(WorkFileState.Direct);
        }

        [Test]
        public void should_keep_chapter_partial_when_lone_part_has_no_total()
        {
            GivenSplitFile(1, null, _chapter1);

            Subject.Recalculate(1);

            StateOf(_chapter1).Should().Be(WorkFileState.Partial);
        }

        [Test]
        public void should_keep_chapter_partial_when_first_part_without_total_is_missing()
        {
            GivenSplitFile(2, null, _chapter1);

            Subject.Recalculate(1);

            StateOf(_chapter1).Should().Be(WorkFileState.Partial);
        }

        [Test]
        public void should_mark_grandchildren_indirect_from_box_set_file()
        {
            var box = GivenWork(WorkKind.Volume, 1m);
            GivenBinding(box, _volume1, _volume2);
            GivenFile(box);

            Subject.Recalculate(1);

            StateOf(_volume1).Should().Be(WorkFileState.Indirect);
            StateOf(_chapter1).Should().Be(WorkFileState.Indirect);
            StateOf(_chapter4).Should().Be(WorkFileState.Indirect);
        }

        [Test]
        public void should_mark_box_set_indirect_when_all_grandchildren_have_files()
        {
            var box = GivenWork(WorkKind.Volume, 1m);
            GivenBinding(box, _volume1, _volume2);
            GivenFile(_chapter1);
            GivenFile(_chapter2);
            GivenFile(_chapter3);
            GivenFile(_chapter4);

            Subject.Recalculate(1);

            StateOf(box).Should().Be(WorkFileState.Indirect);
        }

        [Test]
        public void should_recalculate_deferred_series_when_the_scope_ends()
        {
            using (Subject.DeferRecalculation())
            {
                GivenFile(_volume1);
                Subject.Recalculate(1);
                Subject.Recalculate(1);

                StateOf(_volume1).Should().Be(WorkFileState.Missing);
            }

            StateOf(_volume1).Should().Be(WorkFileState.Direct);
            StateOf(_chapter1).Should().Be(WorkFileState.Indirect);
        }

        [Test]
        public void should_publish_changed_file_states_when_the_scope_ends()
        {
            using (Subject.DeferRecalculation())
            {
                GivenFile(_volume1);
                Subject.Recalculate(1);
            }

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<WorkFileStatesChangedEvent>(e => e.SeriesIds.SequenceEqual(new[] { 1 }) &&
                                                                                    e.Works.Select(w => w.Id).OrderBy(id => id).SequenceEqual(new[] { _volume1.Id, _omnibus.Id, _chapter1.Id, _chapter2.Id }))),
                          Times.Once());
        }

        [Test]
        public void should_not_publish_file_states_without_a_scope()
        {
            GivenFile(_volume1);

            Subject.Recalculate(1);

            Mocker.GetMock<IEventAggregator>().Verify(v => v.PublishEvent(It.IsAny<WorkFileStatesChangedEvent>()), Times.Never());
        }

        [Test]
        public void should_recalculate_deferred_series_when_the_scope_fails()
        {
            Action import = () =>
            {
                using (Subject.DeferRecalculation())
                {
                    GivenFile(_volume1);
                    Subject.Recalculate(1);

                    throw new InvalidOperationException();
                }
            };

            import.Should().Throw<InvalidOperationException>();

            StateOf(_volume1).Should().Be(WorkFileState.Direct);
        }

        [Test]
        public void should_recalculate_at_the_end_of_the_outer_scope()
        {
            using (Subject.DeferRecalculation())
            {
                using (Subject.DeferRecalculation())
                {
                    GivenFile(_volume1);
                    Subject.Recalculate(1);
                }

                StateOf(_volume1).Should().Be(WorkFileState.Missing);
            }

            StateOf(_volume1).Should().Be(WorkFileState.Direct);
        }
    }
}
