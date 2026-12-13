using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class EditionMonitoredServiceFixture : CoreTest<EditionMonitoredService>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;
        private WorkCollection _selected;
        private WorkCollection _hidden;
        private Work _hiddenVolume;
        private Work _hiddenChapter;
        private Work _hiddenExtra;

        [SetUp]
        public void Setup()
        {
            _selected = new WorkCollection { Id = 10, Monitored = true };
            _hidden = new WorkCollection { Id = 20 };
            _series = new Series { Id = 1, SelectedCollectionId = _selected.Id };

            _hiddenVolume = new Work { Id = 3, Kind = WorkKind.Volume, Number = 1 };
            _hiddenChapter = new Work { Id = 4, Kind = WorkKind.Chapter, Number = 1 };
            _hiddenExtra = new Work { Id = 5, Kind = WorkKind.Chapter, Number = 1.5m, CountType = WorkCountType.Extra };

            _seriesWorks = new SeriesWorks
            {
                Works = new List<Work> { new Work { Id = 1, Kind = WorkKind.Volume, Number = 1 }, _hiddenVolume, _hiddenChapter, _hiddenExtra },
                Collections = new List<WorkCollection> { _selected, _hidden },
                Members = new List<WorkCollectionMember>
                {
                    new WorkCollectionMember { CollectionId = _selected.Id, WorkId = 1, Position = 1 },
                    new WorkCollectionMember { CollectionId = _hidden.Id, WorkId = _hiddenVolume.Id, Position = 1 }
                },
                Bindings = new List<WorkBinding>
                {
                    new WorkBinding { ParentWorkId = _hiddenVolume.Id, ChildWorkId = _hiddenChapter.Id },
                    new WorkBinding { ParentWorkId = _hiddenVolume.Id, ChildWorkId = _hiddenExtra.Id }
                }
            };

            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(_series.Id)).Returns(_series);
            Mocker.GetMock<IWorkCollectionRepository>().Setup(s => s.GetBySeriesId(_series.Id)).Returns(() => _seriesWorks.Collections);
        }

        [Test]
        public void should_monitor_every_edition_with_a_file()
        {
            var empty = new WorkCollection { Id = 30 };
            _selected.Monitored = false;
            _seriesWorks.Collections.Add(empty);
            _seriesWorks.Works.Add(new Work { Id = 6, Kind = WorkKind.Volume, Number = 2 });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = empty.Id, WorkId = 6, Position = 1 });

            Mocker.GetMock<IWorkService>().Setup(s => s.GetSeriesWorks(_series.Id)).Returns(_seriesWorks);
            Mocker.GetMock<IWorkService>().Setup(s => s.WorksWithFiles(_series.Id)).Returns(new List<Work> { new Work { Id = 1, FileState = WorkFileState.Direct }, new Work { Id = _hiddenVolume.Id, FileState = WorkFileState.Direct } });

            Subject.MonitorEditionsWithFiles(_series);

            _selected.Monitored.Should().BeTrue();
            _hidden.Monitored.Should().BeTrue();
            empty.Monitored.Should().BeFalse();
        }

        [Test]
        public void should_keep_work_monitoring_when_hidden_edition_is_turned_on()
        {
            Subject.SetEditionsMonitored(_series.Id, new List<int> { _hidden.Id }, true);

            _hidden.Monitored.Should().BeTrue();
            Mocker.GetMock<IWorkMonitoredService>().Invocations.Should().BeEmpty();
            Mocker.GetMock<IWorkLayoutService>().Verify(v => v.Recalculate(_series), Times.Once());
        }

        [Test]
        public void should_recalculate_file_states_when_edition_monitoring_changes()
        {
            Subject.SetEditionsMonitored(_series.Id, new List<int> { _hidden.Id }, true);

            Mocker.GetMock<IWorkFileStateService>().Verify(v => v.Recalculate(_series.Id), Times.Once());
        }

        [Test]
        public void should_keep_work_monitoring_when_hidden_edition_is_turned_off()
        {
            _hidden.Monitored = true;
            _hiddenVolume.Monitored = true;

            Subject.SetEditionsMonitored(_series.Id, new List<int> { _hidden.Id }, false);

            _hidden.Monitored.Should().BeFalse();
            Mocker.GetMock<IWorkMonitoredService>().Invocations.Should().BeEmpty();
            Mocker.GetMock<IWorkLayoutService>().Verify(v => v.Recalculate(_series), Times.Once());
        }

        [Test]
        public void should_turn_off_selected_edition()
        {
            Subject.SetEditionsMonitored(_series.Id, new List<int> { _selected.Id }, false);

            _selected.Monitored.Should().BeFalse();
            Mocker.GetMock<IWorkLayoutService>().Verify(v => v.Recalculate(_series), Times.Once());
        }

        [Test]
        public void should_not_monitor_works_of_selected_edition_when_turned_on()
        {
            _selected.Monitored = false;

            Subject.SetEditionsMonitored(_series.Id, new List<int> { _selected.Id }, true);

            _selected.Monitored.Should().BeTrue();
            Mocker.GetMock<IWorkMonitoredService>().Invocations.Should().BeEmpty();
        }

        [Test]
        public void should_ignore_editions_of_other_series()
        {
            Subject.SetEditionsMonitored(_series.Id, new List<int> { 99 }, true);

            Mocker.GetMock<IWorkCollectionRepository>()
                  .Verify(v => v.SetFields(It.Is<IList<WorkCollection>>(l => l.Any()), It.IsAny<System.Linq.Expressions.Expression<System.Func<WorkCollection, object>>[]>()), Times.Never());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_set_only_selected_edition_toggle(bool monitored)
        {
            _selected.Monitored = !monitored;
            _hidden.Monitored = !monitored;

            Subject.SetSelectedEditionMonitored(_series, monitored);

            _selected.Monitored.Should().Be(monitored);
            _hidden.Monitored.Should().Be(!monitored);
            Mocker.GetMock<IWorkLayoutService>().Verify(v => v.Recalculate(_series), Times.Once());
        }

        [Test]
        public void should_update_auto_tags_after_changing_editions()
        {
            Mocker.GetMock<ISeriesService>().Setup(s => s.UpdateAutoTaggingTags(_series)).Returns(true);

            Subject.SetEditionsMonitored(_series.Id, new List<int> { _hidden.Id }, true);

            Mocker.GetMock<ISeriesService>().Verify(v => v.UpdateTags(It.Is<List<Series>>(l => l.Contains(_series))), Times.Once());
            Mocker.GetMock<IEventAggregator>().Verify(v => v.PublishEvent(It.IsAny<SeriesEditedEvent>()), Times.Never());
        }

        [Test]
        public void should_update_auto_tags_when_selected_edition_changes()
        {
            Mocker.GetMock<ISeriesService>().Setup(s => s.UpdateAutoTaggingTags(_series)).Returns(true);

            Subject.SetSelectedEditionMonitored(_series, false);

            Mocker.GetMock<ISeriesService>().Verify(v => v.UpdateTags(It.Is<List<Series>>(l => l.Contains(_series))), Times.Once());
            Mocker.GetMock<IEventAggregator>().Verify(v => v.PublishEvent(It.IsAny<SeriesEditedEvent>()), Times.Never());
        }

        [Test]
        public void should_not_treat_series_without_edition_as_monitored()
        {
            _series.SelectedCollectionId = null;
            _series.AddOptions = new AddSeriesOptions { Monitor = MonitorTypes.All };

            _series.IsSelectedEditionMonitored().Should().BeFalse();
        }

        [Test]
        public void should_keep_pending_add_monitoring_when_setting_selected_edition()
        {
            _series.SelectedCollectionId = null;
            _series.AddOptions = new AddSeriesOptions { Monitor = MonitorTypes.All };

            Subject.SetSelectedEditionMonitored(_series, false);

            _series.AddOptions.Monitor.Should().Be(MonitorTypes.All);
            Mocker.GetMock<ISeriesService>().Verify(v => v.RemoveAddOptions(It.IsAny<Series>()), Times.Never());
        }

        [Test]
        public void should_read_selected_edition_toggle()
        {
            _series.SelectedCollection = _selected;

            _series.IsSelectedEditionMonitored().Should().BeTrue();
        }

        [Test]
        public void should_not_update_series_when_editions_are_unchanged()
        {
            Subject.SetEditionsMonitored(_series.Id, new List<int> { _selected.Id }, true);

            Mocker.GetMock<IWorkLayoutService>().Verify(v => v.Recalculate(It.IsAny<Series>()), Times.Never());
            Mocker.GetMock<ISeriesService>().Verify(v => v.UpdateSeries(It.IsAny<Series>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_hand_changed_selected_edition_to_series()
        {
            _series.SelectedCollection = new WorkCollection { Id = _selected.Id, Monitored = true };

            Subject.SetSelectedEditionMonitored(_series, false);

            _series.SelectedCollection.Value.Monitored.Should().BeFalse();
            Mocker.GetMock<ISeriesService>().Verify(v => v.UpdateSeries(It.IsAny<Series>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_broadcast_series_after_changing_selected_edition()
        {
            Subject.SetSelectedEditionMonitored(_series, false);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<SeriesWorksMonitoredChangedEvent>(e => e.SeriesIds.Contains(_series.Id))), Times.Once());
        }

        [Test]
        public void should_do_nothing_for_series_without_editions()
        {
            _series.SelectedCollectionId = null;
            _seriesWorks.Collections.Clear();

            Subject.SetSelectedEditionMonitored(_series, true);

            Mocker.GetMock<IWorkLayoutService>().Verify(v => v.Recalculate(It.IsAny<Series>()), Times.Never());
        }

        [Test]
        public void should_unmonitor_every_hidden_edition_and_keep_selected_edition_and_work_flags()
        {
            var other = new WorkCollection { Id = 30, Monitored = true };
            _hidden.Monitored = true;
            _hiddenVolume.Monitored = true;
            _seriesWorks.Collections.Add(other);

            Subject.UnmonitorHiddenEditions(_series);

            _selected.Monitored.Should().BeTrue();
            _hidden.Monitored.Should().BeFalse();
            other.Monitored.Should().BeFalse();
            _hiddenVolume.Monitored.Should().BeTrue();
            Mocker.GetMock<IWorkService>().Invocations.Should().BeEmpty();
            Mocker.GetMock<IWorkLayoutService>().Verify(v => v.Recalculate(_series), Times.Once());
        }
    }
}
