using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.TvTests.ChapterRepositoryTests
{
    [TestFixture]
    public class SetChapterMonitoredBySeriesFixture : DbTest<ChapterRepository, Chapter>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Id = 0)
                                     .With(s => s.Runtime = 30)
                                     .With(s => s.Monitored = true)
                                     .Build();

            _series.Id = Db.Insert(_series).Id;
        }

        private Chapter GivenChapter(int volumeNumber, int chapterNumber, bool hasFile, DateTime? releaseDateUtc, bool monitored = false)
        {
            var chapter = Builder<Chapter>.CreateNew()
                                          .With(e => e.Id = 0)
                                          .With(e => e.SeriesId = _series.Id)
                                          .With(e => e.VolumeNumber = volumeNumber)
                                          .With(e => e.ChapterNumber = chapterNumber)
                                          .With(e => e.ChapterFileId = hasFile ? 1 : 0)
                                          .With(e => e.ReleaseDateUtc = releaseDateUtc)
                                          .With(e => e.Monitored = monitored)
                                          .Build();

            return Db.Insert(chapter);
        }

        private Dictionary<int, bool> MonitoredByChapterId()
        {
            return Subject.GetChapters(_series.Id).ToDictionary(e => e.Id, e => e.Monitored);
        }

        [Test]
        public void should_monitor_all_regular_chapters_and_unmonitor_specials_for_all()
        {
            var special = GivenChapter(0, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var released = GivenChapter(1, 1, false, DateTime.UtcNow.AddDays(-1));
            var withFile = GivenChapter(2, 1, true, DateTime.UtcNow.AddDays(-1));

            Subject.SetMonitored(_series.Id, MonitorTypes.All, 1, 2);

            var monitored = MonitoredByChapterId();
            monitored[special.Id].Should().BeFalse();
            monitored[released.Id].Should().BeTrue();
            monitored[withFile.Id].Should().BeTrue();
        }

        [Test]
        public void should_unmonitor_everything_for_none()
        {
            var special = GivenChapter(0, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var regular = GivenChapter(1, 1, true, DateTime.UtcNow.AddDays(-1), monitored: true);

            Subject.SetMonitored(_series.Id, MonitorTypes.None, 1, 2);

            var monitored = MonitoredByChapterId();
            monitored[special.Id].Should().BeFalse();
            monitored[regular.Id].Should().BeFalse();
        }

        [Test]
        public void should_monitor_only_chapters_without_files_for_missing()
        {
            var missing = GivenChapter(1, 1, false, DateTime.UtcNow.AddDays(-1));
            var existing = GivenChapter(1, 2, true, DateTime.UtcNow.AddDays(-1), monitored: true);

            Subject.SetMonitored(_series.Id, MonitorTypes.Missing, 1, 1);

            var monitored = MonitoredByChapterId();
            monitored[missing.Id].Should().BeTrue();
            monitored[existing.Id].Should().BeFalse();
        }

        [Test]
        public void should_monitor_only_chapters_with_files_for_existing()
        {
            var missing = GivenChapter(1, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var existing = GivenChapter(1, 2, true, DateTime.UtcNow.AddDays(-1));

            Subject.SetMonitored(_series.Id, MonitorTypes.Existing, 1, 1);

            var monitored = MonitoredByChapterId();
            monitored[missing.Id].Should().BeFalse();
            monitored[existing.Id].Should().BeTrue();
        }

        [Test]
        public void should_monitor_future_and_tba_chapters_for_future()
        {
            var released = GivenChapter(1, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var future = GivenChapter(1, 2, false, DateTime.UtcNow.AddDays(7));
            var tba = GivenChapter(1, 3, false, null);

            Subject.SetMonitored(_series.Id, MonitorTypes.Future, 1, 1);

            var monitored = MonitoredByChapterId();
            monitored[released.Id].Should().BeFalse();
            monitored[future.Id].Should().BeTrue();
            monitored[tba.Id].Should().BeTrue();
        }

        [Test]
        public void should_monitor_chapters_within_90_days_and_future_for_recent()
        {
            var old = GivenChapter(1, 1, false, DateTime.UtcNow.AddDays(-200), monitored: true);
            var recent = GivenChapter(1, 2, false, DateTime.UtcNow.AddDays(-5));
            var future = GivenChapter(1, 3, false, DateTime.UtcNow.AddDays(30));
            var tba = GivenChapter(1, 4, false, null);

            Subject.SetMonitored(_series.Id, MonitorTypes.Recent, 1, 1);

            var monitored = MonitoredByChapterId();
            monitored[old.Id].Should().BeFalse();
            monitored[recent.Id].Should().BeTrue();
            monitored[future.Id].Should().BeTrue();
            monitored[tba.Id].Should().BeTrue();
        }

        [Test]
        public void should_monitor_only_pilot_for_pilot()
        {
            var pilot = GivenChapter(1, 1, false, DateTime.UtcNow.AddDays(-1));
            var other = GivenChapter(1, 2, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var laterVolume = GivenChapter(2, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);

            Subject.SetMonitored(_series.Id, MonitorTypes.Pilot, 1, 2);

            var monitored = MonitoredByChapterId();
            monitored[pilot.Id].Should().BeTrue();
            monitored[other.Id].Should().BeFalse();
            monitored[laterVolume.Id].Should().BeFalse();
        }

        [Test]
        public void should_monitor_only_first_volume_for_first_volume()
        {
            var firstVolume = GivenChapter(1, 1, false, DateTime.UtcNow.AddDays(-1));
            var secondVolume = GivenChapter(2, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);

            Subject.SetMonitored(_series.Id, MonitorTypes.FirstVolume, 1, 2);

            var monitored = MonitoredByChapterId();
            monitored[firstVolume.Id].Should().BeTrue();
            monitored[secondVolume.Id].Should().BeFalse();
        }

        [Test]
        public void should_monitor_only_last_volume_for_last_volume()
        {
            var firstVolume = GivenChapter(1, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var lastVolume = GivenChapter(2, 1, false, DateTime.UtcNow.AddDays(-1));

            Subject.SetMonitored(_series.Id, MonitorTypes.LastVolume, 1, 2);

            var monitored = MonitoredByChapterId();
            monitored[firstVolume.Id].Should().BeFalse();
            monitored[lastVolume.Id].Should().BeTrue();
        }

        [Test]
        public void should_only_change_specials_for_monitor_specials()
        {
            var special = GivenChapter(0, 1, false, DateTime.UtcNow.AddDays(-1));
            var regularMonitored = GivenChapter(1, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var regularUnmonitored = GivenChapter(1, 2, false, DateTime.UtcNow.AddDays(-1));

            Subject.SetMonitored(_series.Id, MonitorTypes.MonitorSpecials, 1, 1);

            var monitored = MonitoredByChapterId();
            monitored[special.Id].Should().BeTrue();

            monitored[regularMonitored.Id].Should().BeTrue();
            monitored[regularUnmonitored.Id].Should().BeFalse();
        }

        [Test]
        public void should_only_change_specials_for_unmonitor_specials()
        {
            var special = GivenChapter(0, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var regularMonitored = GivenChapter(1, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var regularUnmonitored = GivenChapter(1, 2, false, DateTime.UtcNow.AddDays(-1));

            Subject.SetMonitored(_series.Id, MonitorTypes.UnmonitorSpecials, 1, 1);

            var monitored = MonitoredByChapterId();
            monitored[special.Id].Should().BeFalse();

            monitored[regularMonitored.Id].Should().BeTrue();
            monitored[regularUnmonitored.Id].Should().BeFalse();
        }

        [Test]
        public void should_return_distinct_volume_numbers_with_monitored_chapters()
        {
            GivenChapter(1, 1, false, DateTime.UtcNow.AddDays(-1));
            GivenChapter(1, 2, true, DateTime.UtcNow.AddDays(-1));
            GivenChapter(2, 1, false, DateTime.UtcNow.AddDays(-1));
            GivenChapter(3, 1, true, DateTime.UtcNow.AddDays(-1));

            var monitoredVolumes = Subject.SetMonitored(_series.Id, MonitorTypes.Missing, 1, 3);

            monitoredVolumes.Should().BeEquivalentTo(new[] { 1, 2 });
        }
    }
}
