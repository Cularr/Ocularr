using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.HistoryTests
{
    [TestFixture]
    public class SharedWorkHistoryFixture : DbTest<HistoryRepository, WorkHistory>
    {
        private Series _series;
        private Series _magazine;
        private Work _chapter;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());

            _series = GivenSeries("series-title");
            _magazine = GivenSeries("weekly-series-title-magazine");

            _chapter = Db.Insert(new Work { SeriesId = _series.Id, ForeignWorkId = Guid.NewGuid(), Kind = WorkKind.Chapter, Number = 823, VolumeNumber = 84, Title = "c", Monitored = true });
            Mocker.Resolve<WorkRepository>().InsertLinks(new[] { new Work { Id = _chapter.Id, SeriesId = _magazine.Id, VolumeNumber = 2016, Monitored = false } });
        }

        private Series GivenSeries(string slug)
        {
            return Db.Insert(new Series { Title = slug, CleanTitle = slug, SortTitle = slug, TitleSlug = slug, Path = $"/series/{slug}", ForeignSeriesId = Guid.NewGuid(), QualityProfileId = 1 });
        }

        private void GivenHistory(int seriesId, int workId)
        {
            Db.Insert(new WorkHistory { SeriesId = seriesId, WorkId = workId, SourceTitle = "test", Date = DateTime.UtcNow, Quality = new QualityModel(Quality.ScanMQ), EventType = WorkHistoryEventType.Grabbed, Languages = new List<Language> { Language.English } });
        }

        [Test]
        public void should_get_paged_history_work_as_seen_from_its_series()
        {
            GivenHistory(_magazine.Id, _chapter.Id);

            var work = Subject.GetPaged(new PagingSpec<WorkHistory> { Page = 1, PageSize = 10, SortKey = "date", SortDirection = SortDirection.Descending }, null, null)
                              .Records.Single().Work;

            work.SeriesId.Should().Be(_magazine.Id);
            work.VolumeNumber.Should().Be(2016);
            work.Monitored.Should().BeFalse();
        }

        [Test]
        public void should_get_history_since_with_work_as_seen_from_its_series()
        {
            GivenHistory(_series.Id, _chapter.Id);

            var work = Subject.Since(DateTime.UtcNow.AddDays(-1), null).Single().Work;

            work.SeriesId.Should().Be(_series.Id);
            work.VolumeNumber.Should().Be(84);
            work.Monitored.Should().BeTrue();
        }

        [Test]
        public void should_only_follow_bindings_of_the_series_in_volume_history()
        {
            var volume = Db.Insert(new Work { SeriesId = _series.Id, ForeignWorkId = Guid.NewGuid(), Kind = WorkKind.Volume, Number = 84, Title = "v", Monitored = true });
            Mocker.Resolve<WorkRepository>().InsertLinks(new[] { new Work { Id = volume.Id, SeriesId = _magazine.Id, Monitored = true } });
            Db.Insert(new WorkBinding { SeriesId = _series.Id, ParentWorkId = volume.Id, ChildWorkId = _chapter.Id });
            GivenHistory(_magazine.Id, _chapter.Id);

            Subject.GetByVolume(_magazine.Id, volume.Id, null).Should().BeEmpty();
            Subject.GetByVolume(_series.Id, volume.Id, null).Should().BeEmpty();

            GivenHistory(_series.Id, _chapter.Id);

            Subject.GetByVolume(_series.Id, volume.Id, null).Single().Work.VolumeNumber.Should().Be(84);
        }

        [Test]
        public void should_get_work_history_with_the_series_of_each_entry()
        {
            GivenHistory(_series.Id, _chapter.Id);
            GivenHistory(_magazine.Id, _chapter.Id);

            var history = Subject.GetByWork(_chapter.Id, null);

            history.Should().HaveCount(2);
            history.Should().OnlyContain(h => h.Series.Id == h.SeriesId && h.Work.SeriesId == h.SeriesId);
            history.Single(h => h.SeriesId == _magazine.Id).Work.VolumeNumber.Should().Be(2016);
        }
    }
}
