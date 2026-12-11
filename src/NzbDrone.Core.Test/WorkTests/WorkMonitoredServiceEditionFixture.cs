using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    public partial class WorkMonitoredServiceFixture
    {
        private List<Work> GivenHiddenEdition()
        {
            var hidden = GivenOtherEdition();
            var second = GivenWork(10, WorkKind.Volume, 1, -100);
            second.InEdition = false;
            second.Monitored = false;
            hidden.Add(second);

            _seriesWorks.Works.Add(second);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = hidden[0].Id, ChildWorkId = hidden[2].Id });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 30, WorkId = hidden[0].Id });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 30, WorkId = second.Id });

            return hidden;
        }

        [Test]
        public void should_monitor_volumes_of_hidden_edition_but_not_its_chapters()
        {
            var hidden = GivenHiddenEdition();

            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.All });

            hidden.Where(w => w.Monitored).Should().BeEquivalentTo(new[] { hidden[0], hidden[3] });
        }

        [Test]
        public void should_pick_first_volume_of_each_edition_without_hidden_chapters()
        {
            var hidden = GivenHiddenEdition();

            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.FirstVolume });

            Monitored().Should().BeEquivalentTo(new[] { _volume1, _chapter1, _chapter2, hidden[0] });
        }

        [Test]
        public void should_not_monitor_chapter_shared_with_selected_edition_through_last_volume_of_hidden_edition()
        {
            var hidden = GivenHiddenEdition();
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = hidden[3].Id, ChildWorkId = _chapter1.Id });

            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.LastVolume });

            Monitored().Should().BeEquivalentTo(new[] { _volume2, _chapter3, hidden[3] });
        }

        [Test]
        public void should_monitor_missing_volumes_of_hidden_edition()
        {
            var hidden = GivenHiddenEdition();

            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.Missing });

            hidden.Where(w => w.Monitored).Should().BeEquivalentTo(new[] { hidden[0], hidden[3] });
        }

        [Test]
        public void should_unmonitor_extra_volume_of_hidden_edition_for_unmonitor_specials()
        {
            var hidden = GivenHiddenEdition();
            hidden[2].Monitored = true;
            hidden[3].Monitored = true;
            hidden[3].CountType = WorkCountType.Extra;

            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.UnmonitorSpecials });

            hidden[3].Monitored.Should().BeFalse();
            hidden[2].Monitored.Should().BeTrue();
        }

        [TestCase(MonitorTypes.All)]
        [TestCase(MonitorTypes.MonitorSpecials)]
        [TestCase(MonitorTypes.UnmonitorSpecials)]
        public void should_unmonitor_chapters_outside_selected_edition_on_add(MonitorTypes monitor)
        {
            var chapter = GivenHiddenEdition()[1];
            chapter.Monitored = true;

            Subject.SetWorkMonitoredStatus(_series, new AddSeriesOptions { Monitor = monitor });

            chapter.Monitored.Should().BeFalse();
        }

        [TestCase(MonitorTypes.All)]
        [TestCase(MonitorTypes.None)]
        public void should_keep_chapters_outside_selected_edition_in_mass_editor(MonitorTypes monitor)
        {
            var chapter = GivenHiddenEdition()[1];
            chapter.Monitored = true;

            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = monitor });

            chapter.Monitored.Should().BeTrue();
        }

        [Test]
        public void should_monitor_first_issue_of_first_year_for_pilot()
        {
            var nextYear = GivenWork(10, WorkKind.Magazine, 1, -14);
            var firstYear = GivenWork(11, WorkKind.Magazine, 20, -380);
            nextYear.VolumeNumber = 2026;
            firstYear.VolumeNumber = 2025;
            var chapter = GivenWork(12, WorkKind.Chapter, 18, -14);
            _seriesWorks.Works = new List<Work> { nextYear, firstYear, chapter };
            _seriesWorks.Bindings = new List<WorkBinding> { new() { ParentWorkId = nextYear.Id, ChildWorkId = chapter.Id } };

            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.Pilot });

            Monitored().Should().BeEquivalentTo(new[] { firstYear });
        }
    }
}
