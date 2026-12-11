using System;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works;
using NzbDrone.Core.Works.Events;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkFileStateServiceFixture : WorkFileStateTestBase
    {
        [Test]
        public void should_mark_all_missing_without_files()
        {
            Subject.Recalculate(1);

            Db.All<Work>().Should().OnlyContain(w => w.FileState == WorkFileState.Missing);
        }

        [Test]
        public void should_mark_bound_chapters_indirect_from_volume_file()
        {
            GivenFile(Volume1);

            Subject.Recalculate(1);

            StateOf(Volume1).Should().Be(WorkFileState.Direct);
            StateOf(Chapter1).Should().Be(WorkFileState.Indirect);
            StateOf(Chapter2).Should().Be(WorkFileState.Indirect);
            StateOf(Chapter3).Should().Be(WorkFileState.Missing);
            StateOf(Omnibus).Should().Be(WorkFileState.Missing);
        }

        [Test]
        public void should_mark_chapter_and_volume_partial_when_one_part_has_a_file()
        {
            var part1 = GivenWork(WorkKind.PartialChapter, 3.1m);
            var part2 = GivenWork(WorkKind.PartialChapter, 3.2m);
            GivenBinding(Chapter3, part1, part2);
            GivenFile(part1);

            Subject.Recalculate(1);

            StateOf(part1).Should().Be(WorkFileState.Direct);
            StateOf(part2).Should().Be(WorkFileState.Missing);
            StateOf(Chapter3).Should().Be(WorkFileState.Partial);
            StateOf(Volume2).Should().Be(WorkFileState.Partial);
        }

        [Test]
        public void should_mark_chapter_indirect_when_all_parts_have_files_beside_incomplete_chapter_part_file()
        {
            var part1 = GivenWork(WorkKind.PartialChapter, 3.1m);
            var part2 = GivenWork(WorkKind.PartialChapter, 3.2m);
            GivenBinding(Chapter3, part1, part2);
            GivenFile(part1);
            GivenFile(part2);
            GivenChapterPartFile(1, 2, Chapter3);

            Subject.Recalculate(1);

            StateOf(Chapter3).Should().Be(WorkFileState.Indirect);
        }

        [Test]
        public void should_mark_volume_indirect_when_all_chapters_have_files()
        {
            GivenFile(Chapter3);
            GivenFile(Chapter4);

            Subject.Recalculate(1);

            StateOf(Volume2).Should().Be(WorkFileState.Indirect);
            StateOf(Volume1).Should().Be(WorkFileState.Missing);
            StateOf(Omnibus).Should().Be(WorkFileState.Partial);
        }

        [Test]
        public void should_not_cover_other_edition_volumes_through_shared_chapters()
        {
            GivenFile(Omnibus);

            Subject.Recalculate(1);

            StateOf(Omnibus).Should().Be(WorkFileState.Direct);
            StateOf(Chapter4).Should().Be(WorkFileState.Indirect);
            StateOf(Volume1).Should().Be(WorkFileState.Missing);
            StateOf(Volume2).Should().Be(WorkFileState.Missing);
        }

        [Test]
        public void should_reset_state_when_file_link_is_gone()
        {
            GivenFile(Volume1);
            Subject.Recalculate(1);

            Db.Delete(Db.All<WorkFileWork>().Single());
            Subject.Recalculate(1);

            StateOf(Volume1).Should().Be(WorkFileState.Missing);
            StateOf(Chapter1).Should().Be(WorkFileState.Missing);
        }

        [Test]
        public void should_keep_unbound_work_direct_only_for_own_file()
        {
            var chapter5 = GivenWork(WorkKind.Chapter, 5m);
            GivenFile(chapter5);

            Subject.Recalculate(1);

            StateOf(chapter5).Should().Be(WorkFileState.Direct);
            StateOf(Omnibus).Should().Be(WorkFileState.Missing);
        }

        [Test]
        public void should_keep_chapter_partial_until_all_chapter_parts_exist()
        {
            GivenChapterPartFile(1, 2, Chapter1);

            Subject.Recalculate(1);

            StateOf(Chapter1).Should().Be(WorkFileState.Partial);
            StateOf(Volume1).Should().Be(WorkFileState.Missing);
        }

        [Test]
        public void should_mark_chapter_direct_when_all_chapter_parts_exist()
        {
            GivenChapterPartFile(1, 2, Chapter1);
            GivenChapterPartFile(2, 2, Chapter1);

            Subject.Recalculate(1);

            StateOf(Chapter1).Should().Be(WorkFileState.Direct);
        }

        [Test]
        public void should_keep_chapter_partial_when_lone_part_has_no_total()
        {
            GivenChapterPartFile(1, null, Chapter1);

            Subject.Recalculate(1);

            StateOf(Chapter1).Should().Be(WorkFileState.Partial);
        }

        [Test]
        public void should_keep_chapter_partial_when_first_part_without_total_is_missing()
        {
            GivenChapterPartFile(2, null, Chapter1);

            Subject.Recalculate(1);

            StateOf(Chapter1).Should().Be(WorkFileState.Partial);
        }

        [Test]
        public void should_mark_grandchildren_indirect_from_box_set_file()
        {
            var box = GivenWork(WorkKind.Volume, 1m);
            GivenBinding(box, Volume1, Volume2);
            GivenFile(box);

            Subject.Recalculate(1);

            StateOf(Volume1).Should().Be(WorkFileState.Indirect);
            StateOf(Chapter1).Should().Be(WorkFileState.Indirect);
            StateOf(Chapter4).Should().Be(WorkFileState.Indirect);
        }

        [Test]
        public void should_mark_box_set_indirect_when_all_grandchildren_have_files()
        {
            var box = GivenWork(WorkKind.Volume, 1m);
            GivenBinding(box, Volume1, Volume2);
            GivenFile(Chapter1);
            GivenFile(Chapter2);
            GivenFile(Chapter3);
            GivenFile(Chapter4);

            Subject.Recalculate(1);

            StateOf(box).Should().Be(WorkFileState.Indirect);
        }

        [Test]
        public void should_recalculate_deferred_series_when_the_scope_ends()
        {
            using (Subject.DeferRecalculation())
            {
                GivenFile(Volume1);
                Subject.Recalculate(1);
                Subject.Recalculate(1);

                StateOf(Volume1).Should().Be(WorkFileState.Missing);
            }

            StateOf(Volume1).Should().Be(WorkFileState.Direct);
            StateOf(Chapter1).Should().Be(WorkFileState.Indirect);
        }

        [Test]
        public void should_publish_changed_file_states_when_the_scope_ends()
        {
            using (Subject.DeferRecalculation())
            {
                GivenFile(Volume1);
                Subject.Recalculate(1);
            }

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<WorkFileStatesChangedEvent>(e => e.SeriesIds.SequenceEqual(new[] { 1 }) &&
                                                                                    e.Works.Select(w => w.Id).OrderBy(id => id).SequenceEqual(new[] { Volume1.Id, Chapter1.Id, Chapter2.Id }))),
                          Times.Once());
        }

        [Test]
        public void should_not_publish_file_states_without_a_scope()
        {
            GivenFile(Volume1);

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
                    GivenFile(Volume1);
                    Subject.Recalculate(1);

                    throw new InvalidOperationException();
                }
            };

            import.Should().Throw<InvalidOperationException>();

            StateOf(Volume1).Should().Be(WorkFileState.Direct);
        }

        [Test]
        public void should_recalculate_at_the_end_of_the_outer_scope()
        {
            using (Subject.DeferRecalculation())
            {
                using (Subject.DeferRecalculation())
                {
                    GivenFile(Volume1);
                    Subject.Recalculate(1);
                }

                StateOf(Volume1).Should().Be(WorkFileState.Missing);
            }

            StateOf(Volume1).Should().Be(WorkFileState.Direct);
        }
    }
}
