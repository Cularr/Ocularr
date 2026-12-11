using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkFileStateEditionFixture : WorkFileStateTestBase
    {
        [Test]
        public void should_cover_volume_through_chapter_files_beside_other_edition_file()
        {
            GivenFile(Chapter1);
            GivenFile(Chapter2);
            GivenFile(Omnibus);

            Subject.Recalculate(1);

            StateOf(Volume1).Should().Be(WorkFileState.Indirect);
            StateOf(Volume2).Should().Be(WorkFileState.Missing);
        }

        [Test]
        public void should_not_cover_volume_through_chapter_linked_to_other_edition_volume_file()
        {
            GivenFile(Omnibus, Chapter1);

            Subject.Recalculate(1);

            StateOf(Chapter1).Should().Be(WorkFileState.Direct);
            StateOf(Volume1).Should().Be(WorkFileState.Missing);
        }

        [Test]
        public void should_not_cover_volume_through_parts_of_chapter_held_by_other_edition_pack()
        {
            var part = GivenWork(WorkKind.PartialChapter, 1.5m);
            GivenBinding(Chapter1, part);
            GivenFile(Omnibus, Chapter1);

            Subject.Recalculate(1);

            StateOf(Volume1).Should().Be(WorkFileState.Missing);
        }

        [Test]
        public void should_cover_same_edition_volume_through_extra_chapters_of_volume_pack()
        {
            GivenCollection(true, Volume1, Volume2);
            GivenCollection(true, Omnibus);
            GivenFile(Volume1, Chapter3);

            Subject.Recalculate(1);

            StateOf(Volume2).Should().Be(WorkFileState.Partial);
            StateOf(Omnibus).Should().Be(WorkFileState.Missing);
        }

        [Test]
        public void should_cover_volume_through_chapter_with_partial_chapters()
        {
            var part1 = GivenWork(WorkKind.PartialChapter, 1.1m);
            var part2 = GivenWork(WorkKind.PartialChapter, 1.2m);
            GivenBinding(Chapter1, part1, part2);
            GivenFile(part1);
            GivenFile(part2);
            GivenFile(Chapter2);

            Subject.Recalculate(1);

            StateOf(Volume1).Should().Be(WorkFileState.Indirect);
        }

        [Test]
        public void should_cover_chapter_through_parts_held_in_volume_pack()
        {
            var part1 = GivenWork(WorkKind.PartialChapter, 3.1m);
            var part2 = GivenWork(WorkKind.PartialChapter, 3.2m);
            GivenBinding(Chapter3, part1, part2);
            GivenFile(Volume1, part1, part2);

            Subject.Recalculate(1);

            StateOf(Chapter3).Should().Be(WorkFileState.Indirect);
        }

        [Test]
        public void should_cover_volume_through_volume_file_of_unmonitored_edition()
        {
            GivenCollection(true, Volume1, Volume2);
            GivenCollection(false, Omnibus);
            GivenFile(Omnibus);

            Subject.Recalculate(1);

            StateOf(Volume1).Should().Be(WorkFileState.Indirect);
            StateOf(Volume2).Should().Be(WorkFileState.Indirect);
        }

        [Test]
        public void should_not_cover_volume_through_volume_file_of_monitored_edition()
        {
            GivenCollection(true, Volume1, Volume2);
            GivenCollection(true, Omnibus);
            GivenFile(Omnibus);

            Subject.Recalculate(1);

            StateOf(Volume1).Should().Be(WorkFileState.Missing);
        }

        [Test]
        public void should_make_volume_partial_through_unmonitored_edition_volume_with_fewer_chapters()
        {
            var otherVolume = GivenWork(WorkKind.Volume, 1m);
            GivenBinding(otherVolume, Chapter1);
            GivenCollection(true, Volume1);
            GivenCollection(false, otherVolume);
            GivenFile(otherVolume);

            Subject.Recalculate(1);

            StateOf(Volume1).Should().Be(WorkFileState.Partial);
        }
    }
}
