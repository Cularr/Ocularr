using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.TvTests.ChapterMonitoredServiceTests
{
    [TestFixture]
    public class LegacySetChapterMontitoredFixture : CoreTest<ChapterMonitoredService>
    {
        private Series _series;
        private List<Chapter> _chapters;

        [SetUp]
        public void Setup()
        {
            var volumes = 4;

            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Volumes = Builder<Volume>.CreateListOfSize(volumes)
                                                                           .All()
                                                                           .With(n => n.Monitored = true)
                                                                           .Build()
                                                                           .ToList())
                                     .Build();

            _chapters = Builder<Chapter>.CreateListOfSize(volumes)
                                        .All()
                                        .With(e => e.Monitored = true)
                                        .With(e => e.ReleaseDateUtc = DateTime.UtcNow.AddDays(-7))

                                        // Missing
                                        .TheFirst(1)
                                        .With(e => e.ChapterFileId = 0)

                                        // Has File
                                        .TheNext(1)
                                        .With(e => e.ChapterFileId = 1)

                                         // Future
                                        .TheNext(1)
                                        .With(e => e.ChapterFileId = 0)
                                        .With(e => e.ReleaseDateUtc = DateTime.UtcNow.AddDays(7))

                                        // Future/TBA
                                        .TheNext(1)
                                        .With(e => e.ChapterFileId = 0)
                                        .With(e => e.ReleaseDateUtc = null)
                                        .Build()
                                        .ToList();

            Mocker.GetMock<IChapterService>()
                  .Setup(s => s.GetChapterBySeries(It.IsAny<int>()))
                  .Returns(_chapters);
        }

        private void GivenSpecials()
        {
            foreach (var chapter in _chapters)
            {
                chapter.VolumeNumber = 0;
            }

            _series.Volumes = new List<Volume> { new Volume { Monitored = false, VolumeNumber = 0 } };
        }

        [Test]
        public void should_be_able_to_monitor_series_without_changing_chapters()
        {
            Subject.SetChapterMonitoredStatus(_series, null);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateSeries(It.IsAny<Series>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.UpdateChapters(It.IsAny<List<Chapter>>()), Times.Never());
        }

        [Test]
        public void should_be_able_to_monitor_all_chapters()
        {
            Subject.SetChapterMonitoredStatus(_series, new MonitoringOptions());

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.UpdateChapters(It.Is<List<Chapter>>(l => l.All(e => e.Monitored))));
        }

        [Test]
        public void should_be_able_to_monitor_missing_chapters_only()
        {
            var monitoringOptions = new MonitoringOptions
                                    {
                                        IgnoreChaptersWithFiles = true,
                                        IgnoreChaptersWithoutFiles = false
                                    };

            Subject.SetChapterMonitoredStatus(_series, monitoringOptions);

            VerifyMonitored(e => !e.HasFile);
            VerifyNotMonitored(e => e.HasFile);
        }

        [Test]
        public void should_be_able_to_monitor_new_chapters_only()
        {
            var monitoringOptions = new MonitoringOptions
            {
                IgnoreChaptersWithFiles = true,
                IgnoreChaptersWithoutFiles = true
            };

            Subject.SetChapterMonitoredStatus(_series, monitoringOptions);

            VerifyMonitored(e => e.ReleaseDateUtc.HasValue && e.ReleaseDateUtc.Value.After(DateTime.UtcNow));
            VerifyMonitored(e => !e.ReleaseDateUtc.HasValue);
            VerifyNotMonitored(e => e.ReleaseDateUtc.HasValue && e.ReleaseDateUtc.Value.Before(DateTime.UtcNow));
        }

        [Test]
        public void should_not_monitor_missing_specials()
        {
            GivenSpecials();

            var monitoringOptions = new MonitoringOptions
            {
                IgnoreChaptersWithFiles = true,
                IgnoreChaptersWithoutFiles = false
            };

            Subject.SetChapterMonitoredStatus(_series, monitoringOptions);

            VerifyNotMonitored(e => e.VolumeNumber == 0);
        }

        [Test]
        public void should_not_monitor_new_specials()
        {
            GivenSpecials();

            var monitoringOptions = new MonitoringOptions
            {
                IgnoreChaptersWithFiles = true,
                IgnoreChaptersWithoutFiles = true
            };

            Subject.SetChapterMonitoredStatus(_series, monitoringOptions);

            VerifyNotMonitored(e => e.VolumeNumber == 0);
        }

        [Test]
        public void should_not_monitor_volume_when_all_chapters_are_monitored_except_latest_volume()
        {
            _series.Volumes = Builder<Volume>.CreateListOfSize(2)
                                             .All()
                                             .With(n => n.Monitored = true)
                                             .Build()
                                             .ToList();

            _chapters = Builder<Chapter>.CreateListOfSize(5)
                                        .All()
                                        .With(e => e.VolumeNumber = 1)
                                        .With(e => e.ChapterFileId = 0)
                                        .With(e => e.ReleaseDateUtc = DateTime.UtcNow.AddDays(-5))
                                        .TheLast(1)
                                        .With(e => e.VolumeNumber = 2)
                                        .Build()
                                        .ToList();

            Mocker.GetMock<IChapterService>()
                  .Setup(s => s.GetChapterBySeries(It.IsAny<int>()))
                  .Returns(_chapters);

            var monitoringOptions = new MonitoringOptions
            {
                IgnoreChaptersWithoutFiles = true
            };

            Subject.SetChapterMonitoredStatus(_series, monitoringOptions);

            VerifyVolumeMonitored(n => n.VolumeNumber == 2);
            VerifyVolumeNotMonitored(n => n.VolumeNumber == 1);
        }

        [Test]
        public void should_ignore_chapters_when_volume_is_not_monitored()
        {
            _series.Volumes.ForEach(s => s.Monitored = false);

            Subject.SetChapterMonitoredStatus(_series, new MonitoringOptions());

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.UpdateChapters(It.Is<List<Chapter>>(l => l.All(e => !e.Monitored))));
        }

        [Test]
        public void should_should_not_monitor_chapters_if_volume_is_not_monitored()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Volumes = Builder<Volume>.CreateListOfSize(2)
                                                                           .TheFirst(1)
                                                                           .With(n => n.Monitored = true)
                                                                           .TheLast(1)
                                                                           .With(n => n.Monitored = false)
                                                                           .Build()
                                                                           .ToList())
                                     .Build();

            var chapters = Builder<Chapter>.CreateListOfSize(10)
                                           .All()
                                           .With(e => e.Monitored = true)
                                           .With(e => e.ChapterFileId = 0)
                                           .With(e => e.ReleaseDateUtc = DateTime.UtcNow.AddDays(-7))
                                           .TheFirst(5)
                                           .With(e => e.VolumeNumber = 1)
                                           .TheLast(5)
                                           .With(e => e.VolumeNumber = 2)
                                           .BuildList();

            Mocker.GetMock<IChapterService>()
                  .Setup(s => s.GetChapterBySeries(It.IsAny<int>()))
                  .Returns(chapters);

            Subject.SetChapterMonitoredStatus(_series, new MonitoringOptions
                                                       {
                                                           IgnoreChaptersWithFiles = true,
                                                           IgnoreChaptersWithoutFiles = false
                                                       });

            VerifyMonitored(e => e.VolumeNumber == 1);
            VerifyNotMonitored(e => e.VolumeNumber == 2);
            VerifyVolumeMonitored(s => s.VolumeNumber == 1);
            VerifyVolumeNotMonitored(s => s.VolumeNumber == 2);
        }

        private void VerifyMonitored(Func<Chapter, bool> predicate)
        {
            Mocker.GetMock<IChapterService>()
                .Verify(v => v.UpdateChapters(It.Is<List<Chapter>>(l => l.Where(predicate).All(e => e.Monitored))));
        }

        private void VerifyNotMonitored(Func<Chapter, bool> predicate)
        {
            Mocker.GetMock<IChapterService>()
                .Verify(v => v.UpdateChapters(It.Is<List<Chapter>>(l => l.Where(predicate).All(e => !e.Monitored))));
        }

        private void VerifyVolumeMonitored(Func<Volume, bool> predicate)
        {
            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateSeries(It.Is<Series>(s => s.Volumes.Where(predicate).All(n => n.Monitored)), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        private void VerifyVolumeNotMonitored(Func<Volume, bool> predicate)
        {
            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateSeries(It.Is<Series>(s => s.Volumes.Where(predicate).All(n => !n.Monitored)), It.IsAny<bool>(), It.IsAny<bool>()));
        }
    }
}
