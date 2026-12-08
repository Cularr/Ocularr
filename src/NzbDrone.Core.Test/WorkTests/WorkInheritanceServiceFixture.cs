using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkInheritanceServiceFixture : CoreTest<WorkInheritanceService>
    {
        private List<Work> _stored;
        private List<WorkBinding> _bindings;

        [SetUp]
        public void Setup()
        {
            _stored = new List<Work>();
            _bindings = new List<WorkBinding>();

            Mocker.GetMock<IWorkRepository>().Setup(s => s.GetBySeriesId(1)).Returns(_stored);
            Mocker.GetMock<IWorkBindingRepository>().Setup(s => s.GetBySeriesId(1)).Returns(_bindings);
        }

        private Work GivenWork(int id, WorkKind kind, bool monitored, bool inEdition = true, Work parent = null)
        {
            _stored.Add(new Work { Id = id, SeriesId = 1, Kind = kind, Monitored = monitored, InEdition = inEdition });

            if (parent != null)
            {
                _bindings.Add(new WorkBinding { ParentWorkId = parent.Id, ChildWorkId = id });
            }

            return new Work { Id = id, SeriesId = 1, Kind = kind, Monitored = monitored, InEdition = true };
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_follow_volume_of_selected_edition(bool volumeMonitored)
        {
            var volume = GivenWork(1, WorkKind.Volume, volumeMonitored);
            var chapter = GivenWork(2, WorkKind.Chapter, !volumeMonitored, parent: volume);

            Subject.Inherit(1, new List<Work> { chapter }, new List<WorkBinding>());

            chapter.Monitored.Should().Be(volumeMonitored);
            Mocker.GetMock<IWorkRepository>().Verify(v => v.SetMonitored(1, It.Is<IEnumerable<int>>(ids => ids.SequenceEqual(new[] { 2 })), volumeMonitored), Times.Once());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_keep_flag_when_only_bound_to_hidden_volume(bool chapterMonitored)
        {
            var volume = GivenWork(1, WorkKind.Volume, !chapterMonitored, false);
            var chapter = GivenWork(2, WorkKind.Chapter, chapterMonitored, parent: volume);

            Subject.Inherit(1, new List<Work> { chapter }, new List<WorkBinding>());

            chapter.Monitored.Should().Be(chapterMonitored);
            Mocker.GetMock<IWorkRepository>().Verify(v => v.SetMonitored(It.IsAny<int>(), It.Is<IEnumerable<int>>(ids => ids.Any()), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_ignore_monitored_hidden_volume_next_to_unmonitored_selected_volume()
        {
            var selected = GivenWork(1, WorkKind.Volume, false);
            var hidden = GivenWork(2, WorkKind.Volume, true, false);
            var chapter = GivenWork(3, WorkKind.Chapter, true, parent: selected);
            _bindings.Add(new WorkBinding { ParentWorkId = hidden.Id, ChildWorkId = chapter.Id });

            Subject.Inherit(1, new List<Work> { chapter }, new List<WorkBinding>());

            chapter.Monitored.Should().BeFalse();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_let_partial_chapter_follow_its_chapter_after_the_chapter_inherited(bool volumeMonitored)
        {
            var volume = GivenWork(1, WorkKind.Volume, volumeMonitored);
            var chapter = GivenWork(2, WorkKind.Chapter, !volumeMonitored, parent: volume);
            var partial = GivenWork(3, WorkKind.PartialChapter, !volumeMonitored, parent: chapter);

            Subject.Inherit(1, new List<Work> { partial, chapter }, new List<WorkBinding>());

            chapter.Monitored.Should().Be(volumeMonitored);
            partial.Monitored.Should().Be(volumeMonitored);
        }

        [Test]
        public void should_not_change_volumes()
        {
            var volume = GivenWork(1, WorkKind.Volume, false);

            Subject.Inherit(1, new List<Work> { volume }, new List<WorkBinding>());

            volume.Monitored.Should().BeFalse();
        }

        [Test]
        public void should_let_existing_chapter_follow_volume_of_selected_edition_it_is_newly_bound_to()
        {
            var volume = GivenWork(1, WorkKind.Volume, false);
            GivenWork(2, WorkKind.Chapter, true, parent: volume);

            Subject.Inherit(1, new List<Work>(), new List<WorkBinding> { _bindings[0] });

            _stored.Single(w => w.Id == 2).Monitored.Should().BeFalse();
            Mocker.GetMock<IWorkRepository>().Verify(v => v.SetMonitored(1, It.Is<IEnumerable<int>>(ids => ids.SequenceEqual(new[] { 2 })), false), Times.Once());
        }

        [Test]
        public void should_not_touch_existing_chapter_newly_bound_to_hidden_volume()
        {
            var selected = GivenWork(1, WorkKind.Volume, true);
            var hidden = GivenWork(2, WorkKind.Volume, true, false);
            GivenWork(3, WorkKind.Chapter, false, parent: selected);
            var hiddenBinding = new WorkBinding { ParentWorkId = hidden.Id, ChildWorkId = 3 };
            _bindings.Add(hiddenBinding);

            Subject.Inherit(1, new List<Work>(), new List<WorkBinding> { hiddenBinding });

            _stored.Single(w => w.Id == 3).Monitored.Should().BeFalse();
        }

        [Test]
        public void should_pass_change_on_to_existing_parts_of_the_chapter()
        {
            var volume = GivenWork(1, WorkKind.Volume, true);
            var chapter = GivenWork(2, WorkKind.Chapter, false, parent: volume);
            GivenWork(3, WorkKind.PartialChapter, false, parent: chapter);

            Subject.Inherit(1, new List<Work>(), new List<WorkBinding> { _bindings[0] });

            _stored.Where(w => w.Monitored).Select(w => w.Id).Should().BeEquivalentTo(new[] { 1, 2, 3 });
        }

        [Test]
        public void should_not_load_works_when_nothing_was_added_or_bound()
        {
            Subject.Inherit(1, new List<Work>(), new List<WorkBinding>());

            Mocker.GetMock<IWorkRepository>().Verify(v => v.GetBySeriesId(It.IsAny<int>()), Times.Never());
        }
    }
}
