using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class EditionSwitchServiceFixture : CoreTest<EditionSwitchService>
    {
        private Series _series;
        private List<WorkCollection> _collections;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, SelectedCollectionId = 20, Ordering = Order.Hierarchical };
            _collections = new List<WorkCollection>
            {
                new WorkCollection { Id = 10, SeriesId = 1, Kind = WorkKind.Volume },
                new WorkCollection { Id = 20, SeriesId = 1, Kind = WorkKind.Chapter }
            };

            Mocker.GetMock<IWorkCollectionRepository>()
                  .Setup(s => s.GetBySeriesId(_series.Id))
                  .Returns(_collections);
        }

        private WorkCollection Collection(int id)
        {
            return _collections.Single(c => c.Id == id);
        }

        private void GivenSwitch(bool oldMonitored, bool newMonitored)
        {
            Collection(10).Monitored = oldMonitored;
            Collection(20).Monitored = newMonitored;

            Subject.Apply(_series, new Series { Id = _series.Id, SelectedCollectionId = 10 });
        }

        [Test]
        public void should_move_monitored_toggle_to_new_selected_edition()
        {
            GivenSwitch(true, false);

            Collection(10).Monitored.Should().BeFalse();
            Collection(20).Monitored.Should().BeTrue();
        }

        [Test]
        public void should_recalculate_file_states_when_toggle_moves()
        {
            GivenSwitch(true, false);

            Mocker.GetMock<IWorkFileStateService>().Verify(v => v.Recalculate(_series.Id), Times.Once());
        }

        [Test]
        public void should_keep_new_edition_monitored_when_it_was_already_monitored()
        {
            GivenSwitch(false, true);

            Collection(10).Monitored.Should().BeFalse();
            Collection(20).Monitored.Should().BeTrue();
        }

        [Test]
        public void should_leave_editions_off_when_old_selected_edition_was_off()
        {
            GivenSwitch(false, false);

            Collection(10).Monitored.Should().BeFalse();
            Collection(20).Monitored.Should().BeFalse();
            Mocker.GetMock<IWorkFileStateService>().Verify(v => v.Recalculate(It.IsAny<int>()), Times.Never());
            Mocker.GetMock<IWorkCollectionRepository>()
                  .Verify(v => v.SetFields(It.IsAny<IList<WorkCollection>>(), It.IsAny<System.Linq.Expressions.Expression<System.Func<WorkCollection, object>>[]>()), Times.Never());
        }

        [Test]
        public void should_only_switch_view_when_another_edition_is_monitored()
        {
            var other = new WorkCollection { Id = 30, SeriesId = 1, Monitored = true };
            _collections.Add(other);

            GivenSwitch(true, false);

            Collection(10).Monitored.Should().BeTrue();
            Collection(20).Monitored.Should().BeFalse();
            other.Monitored.Should().BeTrue();
            _series.Ordering.Should().Be(Order.Sequential);
            Mocker.GetMock<IWorkCollectionRepository>()
                  .Verify(v => v.SetFields(It.IsAny<IList<WorkCollection>>(), It.IsAny<System.Linq.Expressions.Expression<System.Func<WorkCollection, object>>[]>()), Times.Never());
        }

        [Test]
        public void should_keep_old_edition_monitored_when_new_edition_was_already_monitored()
        {
            GivenSwitch(true, true);

            Collection(10).Monitored.Should().BeTrue();
            Collection(20).Monitored.Should().BeTrue();
        }

        [Test]
        public void should_hand_new_selected_edition_to_series()
        {
            GivenSwitch(true, false);

            _series.SelectedCollection.Value.Should().BeSameAs(Collection(20));
            _series.Ordering.Should().Be(Order.Sequential);
        }

        [Test]
        public void should_recalculate_layout_after_switch()
        {
            GivenSwitch(true, false);

            Mocker.GetMock<IWorkLayoutService>().Verify(v => v.Recalculate(_series), Times.Once());
        }

        [Test]
        public void should_not_change_work_monitoring_when_switching()
        {
            var works = new SeriesWorks { Works = new List<Work> { new Work { Id = 1, Kind = WorkKind.Chapter, Monitored = true } }, Collections = _collections, Members = new List<WorkCollectionMember>(), Bindings = new List<WorkBinding>() };
            Mocker.GetMock<IWorkService>().Setup(s => s.GetSeriesWorks(_series.Id)).Returns(works);
            Mocker.SetConstant<IWorkLayoutService>(Mocker.Resolve<WorkLayoutService>());

            GivenSwitch(true, false);

            works.Works.Should().OnlyContain(w => w.Monitored);
            Mocker.GetMock<IWorkService>()
                  .Verify(v => v.SetMonitored(It.IsAny<int>(), It.IsAny<IEnumerable<int>>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_do_nothing_without_switch()
        {
            Collection(20).Monitored = false;

            Subject.Apply(_series, new Series { Id = _series.Id, SelectedCollectionId = 20 });

            _series.Ordering.Should().Be(Order.Hierarchical);
            Mocker.GetMock<IWorkCollectionRepository>().Verify(v => v.GetBySeriesId(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_ignore_edition_of_other_series()
        {
            _series.SelectedCollectionId = 99;

            Subject.Apply(_series, new Series { Id = _series.Id, SelectedCollectionId = 10 });

            _series.Ordering.Should().Be(Order.Hierarchical);
        }
    }
}
