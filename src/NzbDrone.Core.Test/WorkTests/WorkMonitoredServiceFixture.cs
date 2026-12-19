using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public partial class WorkMonitoredServiceFixture : CoreTest<WorkMonitoredService>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;
        private Work _volume1;
        private Work _volume2;
        private Work _chapter1;
        private Work _chapter2;
        private Work _chapter3;
        private Work _extra;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Id = 1)
                                     .Build();

            _volume1 = GivenWork(1, WorkKind.Volume, 1, -60);
            _volume2 = GivenWork(2, WorkKind.Volume, 2, -1);
            _chapter1 = GivenWork(3, WorkKind.Chapter, 1, -120);
            _chapter2 = GivenWork(4, WorkKind.Chapter, 2, -60);
            _chapter3 = GivenWork(5, WorkKind.Chapter, 3, 10);
            _extra = GivenWork(6, WorkKind.Chapter, 0.5m, -30);
            _extra.CountType = WorkCountType.Extra;

            _chapter1.FileState = WorkFileState.Direct;

            _seriesWorks = new SeriesWorks
            {
                Works = new List<Work> { _volume1, _volume2, _chapter1, _chapter2, _chapter3, _extra },
                Bindings = new List<WorkBinding>
                {
                    new WorkBinding { ParentWorkId = _volume1.Id, ChildWorkId = _chapter1.Id },
                    new WorkBinding { ParentWorkId = _volume1.Id, ChildWorkId = _chapter2.Id },
                    new WorkBinding { ParentWorkId = _volume2.Id, ChildWorkId = _chapter3.Id }
                }
            };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(_series.Id))
                  .Returns(_seriesWorks);
        }

        private Work GivenWork(int id, WorkKind kind, decimal number, int releaseDays)
        {
            return new Work
            {
                Id = id,
                SeriesId = 1,
                Kind = kind,
                Number = number,
                Monitored = true,
                ReleaseDateUtc = DateTime.UtcNow.AddDays(releaseDays)
            };
        }

        private List<Work> Monitored()
        {
            return _seriesWorks.Works.Where(w => w.Monitored).ToList();
        }

        [Test]
        public void should_update_series_without_changing_works_when_options_are_null()
        {
            Subject.SetWorkMonitoredStatus(_series, null);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateSeries(_series, It.IsAny<bool>()), Times.Once());

            Mocker.GetMock<IWorkService>()
                  .Verify(v => v.UpdateWorks(It.IsAny<List<Work>>()), Times.Never());

            Mocker.GetMock<IWorkService>()
                  .Verify(v => v.SetMonitored(It.IsAny<int>(), It.IsAny<IEnumerable<int>>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_do_nothing_when_skip()
        {
            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.Skip });

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateSeries(It.IsAny<Series>(), It.IsAny<bool>()), Times.Never());

            Mocker.GetMock<IWorkService>()
                  .Verify(v => v.UpdateWorks(It.IsAny<List<Work>>()), Times.Never());
        }

        [Test]
        public void should_monitor_all_regular_works_and_unmonitor_extras_for_all()
        {
            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.All });

            Monitored().Should().BeEquivalentTo(new[] { _volume1, _volume2, _chapter1, _chapter2, _chapter3 });

            Mocker.GetMock<IWorkService>()
                  .Verify(v => v.SetMonitored(_series.Id, It.Is<IEnumerable<int>>(ids => ids.OrderBy(i => i).SequenceEqual(new[] { 1, 2, 3, 4, 5 })), true), Times.Once());

            Mocker.GetMock<IWorkService>()
                  .Verify(v => v.SetMonitored(_series.Id, It.Is<IEnumerable<int>>(ids => ids.SequenceEqual(new[] { 6 })), false), Times.Once());

            Mocker.GetMock<IWorkService>()
                  .Verify(v => v.UpdateWorks(It.IsAny<List<Work>>()), Times.Never());
        }

        [Test]
        public void should_unmonitor_everything_for_none()
        {
            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.None });

            Monitored().Should().BeEmpty();
        }

        [Test]
        public void should_monitor_only_works_without_files_for_missing()
        {
            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.Missing });

            Monitored().Should().BeEquivalentTo(new[] { _volume1, _volume2, _chapter2, _chapter3 });
        }

        [Test]
        public void should_monitor_only_works_with_files_for_existing()
        {
            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.Existing });

            Monitored().Should().BeEquivalentTo(new[] { _chapter1 });
        }

        [Test]
        public void should_monitor_future_works_for_future()
        {
            _chapter2.ReleaseDateUtc = null;

            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.Future });

            Monitored().Should().BeEquivalentTo(new[] { _chapter2, _chapter3 });
        }

        [Test]
        public void should_monitor_works_within_90_days_and_future_for_recent()
        {
            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.Recent });

            Monitored().Should().BeEquivalentTo(new[] { _volume1, _volume2, _chapter2, _chapter3 });
        }

        [Test]
        public void should_monitor_only_first_chapter_for_pilot()
        {
            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.Pilot });

            Monitored().Should().BeEquivalentTo(new[] { _chapter1 });
        }

        [Test]
        public void should_monitor_only_first_magazine_issue_for_pilot()
        {
            var first = GivenWork(10, WorkKind.Magazine, 1, -14);
            var second = GivenWork(11, WorkKind.Magazine, 2, -7);
            _seriesWorks.Works = new List<Work> { first, second };
            _seriesWorks.Bindings = new List<WorkBinding>();

            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.Pilot });

            Monitored().Should().BeEquivalentTo(new[] { first });
        }

        [Test]
        public void should_monitor_first_volume_and_its_chapters_for_first_volume()
        {
            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.FirstVolume });

            Monitored().Should().BeEquivalentTo(new[] { _volume1, _chapter1, _chapter2 });
        }

        [Test]
        public void should_monitor_partial_chapters_of_first_volume_and_pilot()
        {
            var partial = GivenWork(20, WorkKind.PartialChapter, 1.1m, -120);
            _seriesWorks.Works.Add(partial);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = _chapter1.Id, ChildWorkId = partial.Id });

            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.FirstVolume });

            Monitored().Should().BeEquivalentTo(new[] { _volume1, _chapter1, _chapter2, partial });

            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.Pilot });

            Monitored().Should().BeEquivalentTo(new[] { _chapter1, partial });
        }

        [Test]
        public void should_monitor_last_volume_and_its_chapters_for_last_volume()
        {
            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.LastVolume });

            Monitored().Should().BeEquivalentTo(new[] { _volume2, _chapter3 });
        }

        [Test]
        public void should_only_change_extras_for_monitor_specials()
        {
            _chapter2.Monitored = false;
            _extra.Monitored = false;

            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.MonitorSpecials });

            Monitored().Should().BeEquivalentTo(new[] { _volume1, _volume2, _chapter1, _chapter3, _extra });
        }

        [Test]
        public void should_only_change_extras_for_unmonitor_specials()
        {
            _chapter2.Monitored = false;

            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.UnmonitorSpecials });

            Monitored().Should().BeEquivalentTo(new[] { _volume1, _volume2, _chapter1, _chapter3 });
        }

        [Test]
        public void should_unmonitor_works_with_files_when_legacy_ignores_them()
        {
            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { IgnoreChaptersWithFiles = true });

            _chapter1.Monitored.Should().BeFalse();
            _chapter2.Monitored.Should().BeTrue();
        }

        [Test]
        public void should_unmonitor_released_works_without_files_when_legacy_ignores_them()
        {
            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { IgnoreChaptersWithoutFiles = true });

            _chapter1.Monitored.Should().BeTrue();
            _chapter2.Monitored.Should().BeFalse();
            _chapter3.Monitored.Should().BeTrue();
        }

        private List<Work> GivenOtherEdition()
        {
            var volume = GivenWork(7, WorkKind.Volume, 0, -200);
            var chapter = GivenWork(8, WorkKind.Chapter, 1, -200);
            var extra = GivenWork(9, WorkKind.Chapter, 0.5m, -200);
            var other = new List<Work> { volume, chapter, extra };

            chapter.FileState = WorkFileState.Direct;
            extra.CountType = WorkCountType.Extra;
            other.ForEach(w =>
            {
                w.InEdition = false;
                w.Monitored = false;
            });

            _seriesWorks.Works.AddRange(other);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = chapter.Id });

            return other;
        }

        [TestCase(MonitorTypes.All)]
        [TestCase(MonitorTypes.Existing)]
        [TestCase(MonitorTypes.MonitorSpecials)]
        public void should_not_monitor_works_outside_edition(MonitorTypes monitor)
        {
            var other = GivenOtherEdition();

            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = monitor });

            other.Should().OnlyContain(w => !w.Monitored);
        }

        [TestCase(MonitorTypes.All, true)]
        [TestCase(MonitorTypes.Pilot, false)]
        public void should_include_chapters_of_hidden_chapter_edition_on_add(MonitorTypes monitor, bool monitored)
        {
            var chapter = GivenWork(7, WorkKind.Chapter, 4, -10);
            var part = GivenWork(8, WorkKind.PartialChapter, 4.1m, -10);
            chapter.InEdition = false;
            part.InEdition = false;
            _seriesWorks.Works.AddRange(new[] { chapter, part });
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = part.Id });
            _seriesWorks.Collections.Add(new WorkCollection { Id = 1, Kind = WorkKind.Chapter });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 1, WorkId = chapter.Id });

            Subject.SetWorkMonitoredStatus(_series, new AddSeriesOptions { Monitor = monitor });

            chapter.Monitored.Should().Be(monitored);
            part.Monitored.Should().Be(monitored);
            _chapter1.Monitored.Should().BeTrue();
        }

        [Test]
        public void should_pick_first_volume_of_edition()
        {
            GivenOtherEdition();

            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.FirstVolume });

            Monitored().Should().BeEquivalentTo(new[] { _volume1, _chapter1, _chapter2 });
        }

        [Test]
        public void should_not_monitor_works_outside_edition_for_legacy_options()
        {
            var other = GivenOtherEdition();

            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions());

            other.Should().OnlyContain(w => !w.Monitored);
        }

        [Test]
        public void should_keep_hand_monitored_extra_outside_edition_for_unmonitor_specials()
        {
            var extra = GivenOtherEdition().Single(w => w.CountType == WorkCountType.Extra);
            extra.Monitored = true;

            Subject.SetWorkMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.UnmonitorSpecials });

            extra.Monitored.Should().BeTrue();
            _extra.Monitored.Should().BeFalse();
        }
    }
}
