using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Commands;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class ApplyEditionProfileServiceFixture : CoreTest<ApplyEditionProfileService>
    {
        private Series _series;
        private List<WorkCollection> _collections;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, EditionProfileId = 5, SelectedCollectionId = 1 };
            _collections = Enumerable.Range(1, 3).Select(i => new WorkCollection { Id = i, Monitored = i == 1 }).ToList();

            Mocker.GetMock<IWorkCollectionRepository>().Setup(s => s.GetBySeriesId(It.IsAny<int>())).Returns(_collections);
            Mocker.SetConstant<IEditionMonitoredService>(Mocker.Resolve<EditionMonitoredService>());
        }

        private void GivenProfileEditions(params int[] ids)
        {
            Mocker.GetMock<IEditionSelectionService>()
                  .Setup(s => s.SelectByProfile(It.IsAny<Series>()))
                  .Returns(ids.Select(id => _collections.Single(c => c.Id == id)).ToList());
        }

        private void GivenMonitored(params int[] ids)
        {
            _collections.ForEach(c => c.Monitored = ids.Contains(c.Id));
        }

        private void GivenSeries(params Series[] series)
        {
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetAllSeries()).Returns(series.ToList());
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(It.IsAny<int>())).Returns<int>(id => series.Single(s => s.Id == id));
        }

        private List<int> MonitoredIds => _collections.Where(c => c.Monitored).Select(c => c.Id).ToList();

        [Test]
        public void should_select_and_monitor_editions_of_profile()
        {
            GivenProfileEditions(3, 2);

            Subject.Apply(_series);

            _series.SelectedCollectionId.Should().Be(3);
            MonitoredIds.Should().Equal(2, 3);
            Mocker.GetMock<ISeriesService>().Verify(v => v.UpdateSeries(_series, It.IsAny<bool>()), Times.Once());
        }

        [TestCase(5, 3)]
        [TestCase(0, 1)]
        public void should_select_edition_of_profile_without_saving(int profileId, int expected)
        {
            _series.EditionProfileId = profileId;
            GivenProfileEditions(3, 2);

            Subject.SelectEdition(_series);

            _series.SelectedCollectionId.Should().Be(expected);
            MonitoredIds.Should().Equal(1);
            Mocker.GetMock<ISeriesService>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_keep_unmonitored_series_unmonitored()
        {
            GivenMonitored();
            GivenProfileEditions(3, 2);

            Subject.Apply(_series);

            _series.SelectedCollectionId.Should().Be(3);
            MonitoredIds.Should().BeEmpty();
        }

        [Test]
        public void should_not_save_series_that_already_matches()
        {
            GivenProfileEditions(1);

            Subject.Apply(_series);

            Mocker.GetMock<ISeriesService>().Verify(v => v.UpdateSeries(It.IsAny<Series>(), It.IsAny<bool>()), Times.Never());
            Mocker.GetMock<IWorkCollectionRepository>().Verify(v => v.GetBySeriesId(It.IsAny<int>()), Times.AtLeastOnce());
            Mocker.GetMock<IWorkCollectionRepository>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_only_apply_changed_profile_to_its_series()
        {
            var other = new Series { Id = 2, EditionProfileId = 6, SelectedCollectionId = 1 };
            var manual = new Series { Id = 3, SelectedCollectionId = 1 };
            GivenProfileEditions(2);
            GivenSeries(_series, other, manual);

            Subject.Execute(new ApplyEditionProfileCommand(5));
            Subject.Apply(manual);

            new[] { _series, other, manual }.Select(s => s.SelectedCollectionId).Should().Equal(2, 1, 1);
        }

        [Test]
        public void should_not_apply_profile_to_series_switched_to_manual_meanwhile()
        {
            var manual = new Series { Id = 1, SelectedCollectionId = 1 };
            GivenProfileEditions(2);
            GivenSeries(_series);
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(1)).Returns(manual);

            Subject.Execute(new ApplyEditionProfileCommand(5));

            MonitoredIds.Should().Equal(1);
            Mocker.GetMock<ISeriesService>().Verify(v => v.UpdateSeries(It.IsAny<Series>(), It.IsAny<bool>()), Times.Never());
        }

        [TestCase(1, new[] { 1 }, new[] { 1 }, true)]
        [TestCase(1, new[] { 1 }, new[] { 1, 2 }, false)]
        [TestCase(1, new[] { 1 }, new int[0], true)]
        [TestCase(2, new[] { 1 }, new[] { 2 }, false)]
        [TestCase(2, new[] { 1 }, new int[0], false)]
        [TestCase(2, new[] { 1, 2 }, new[] { 1, 2 }, true)]
        [TestCase(1, new[] { 1, 2 }, new[] { 1 }, false)]
        [TestCase(1, new[] { 1, 2 }, new[] { 2 }, true)]
        public void should_switch_to_manual_when_editions_no_longer_match(int selected, int[] profile, int[] monitored, bool matches)
        {
            _series.SelectedCollectionId = selected;
            GivenProfileEditions(profile);
            GivenMonitored(monitored);

            Subject.SwitchToManualIfEditionsDiffer(_series);

            _series.EditionProfileId.Should().Be(matches ? 5 : 0);
            Mocker.GetMock<ISeriesService>().Verify(v => v.UpdateSeries(_series, It.IsAny<bool>()), matches ? Times.Never() : Times.Once());
        }
    }
}
