using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.TvTests.ChapterMonitoredServiceTests
{
    [TestFixture]
    public class SetChapterMontitoredFixture : CoreTest<ChapterMonitoredService>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Status = SeriesStatusType.Continuing)
                                     .With(s => s.Volumes = new List<Volume>
                                                            {
                                                                new Volume { VolumeNumber = 0, Monitored = true },
                                                                new Volume { VolumeNumber = 1, Monitored = true },
                                                                new Volume { VolumeNumber = 2, Monitored = true }
                                                            })
                                     .Build();

            GivenMonitoredVolumes(_series.Volumes.Where(s => s.VolumeNumber > 0 && s.Monitored)
                                                 .Select(s => s.VolumeNumber)
                                                 .ToArray());
        }

        private void GivenMonitoredVolumes(params int[] volumeNumbers)
        {
            Mocker.GetMock<IChapterService>()
                  .Setup(s => s.SetChapterMonitoredBySeries(It.IsAny<int>(), It.IsAny<MonitorTypes>(), It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(volumeNumbers.ToList());
        }

        [Test]
        public void should_update_series_without_changing_chapters_when_options_are_null()
        {
            Subject.SetChapterMonitoredStatus(_series, null);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateSeries(It.IsAny<Series>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.SetChapterMonitoredBySeries(It.IsAny<int>(), It.IsAny<MonitorTypes>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_do_nothing_when_skip()
        {
            Subject.SetChapterMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.Skip });

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.SetChapterMonitoredBySeries(It.IsAny<int>(), It.IsAny<MonitorTypes>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never());

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateSeries(It.IsAny<Series>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_apply_monitored_status_with_first_and_last_volume()
        {
            Subject.SetChapterMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.Missing });

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.SetChapterMonitoredBySeries(_series.Id, MonitorTypes.Missing, 1, 2), Times.Once());
        }

        [Test]
        public void should_monitor_last_volume_when_monitoring_all()
        {
            Subject.SetChapterMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.All });

            VerifyVolumeMonitored(2);
        }

        [Test]
        public void should_monitor_last_volume_when_monitoring_future_and_series_continuing()
        {
            _series.Status = SeriesStatusType.Continuing;

            Subject.SetChapterMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.Future });

            VerifyVolumeMonitored(2);
        }

        [Test]
        public void should_monitor_last_volume_when_monitoring_future_and_series_upcoming()
        {
            _series.Status = SeriesStatusType.Upcoming;

            Subject.SetChapterMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.Future });

            VerifyVolumeMonitored(2);
        }

        [Test]
        public void should_not_monitor_last_volume_when_monitoring_future_and_series_ended()
        {
            _series.Status = SeriesStatusType.Ended;

            GivenMonitoredVolumes();

            Subject.SetChapterMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.Future });

            VerifyVolumeNotMonitored(2);
        }

        [Test]
        public void should_not_monitor_first_volume_when_monitoring_pilot()
        {
            GivenMonitoredVolumes(1);

            Subject.SetChapterMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.Pilot });

            VerifyVolumeNotMonitored(1);
        }

        [Test]
        public void should_monitor_volume_with_monitored_chapters()
        {
            GivenMonitoredVolumes(1);

            Subject.SetChapterMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.Missing });

            VerifyVolumeMonitored(1);
            VerifyVolumeNotMonitored(2);
        }

        [Test]
        public void should_unmonitor_volumes_without_monitored_chapters()
        {
            GivenMonitoredVolumes();

            Subject.SetChapterMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.None });

            VerifyVolumeNotMonitored(0);
            VerifyVolumeNotMonitored(1);
            VerifyVolumeNotMonitored(2);
        }

        [Test]
        public void should_monitor_specials_volume_when_specials_have_monitored_chapters()
        {
            GivenMonitoredVolumes(0);

            Subject.SetChapterMonitoredStatus(_series, new MonitoringOptions { Monitor = MonitorTypes.MonitorSpecials });

            VerifyVolumeMonitored(0);
        }

        private void VerifyVolumeMonitored(int volumeNumber)
        {
            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateSeries(It.Is<Series>(s => s.Volumes.Single(n => n.VolumeNumber == volumeNumber).Monitored), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        private void VerifyVolumeNotMonitored(int volumeNumber)
        {
            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateSeries(It.Is<Series>(s => !s.Volumes.Single(n => n.VolumeNumber == volumeNumber).Monitored), It.IsAny<bool>(), It.IsAny<bool>()));
        }
    }
}
