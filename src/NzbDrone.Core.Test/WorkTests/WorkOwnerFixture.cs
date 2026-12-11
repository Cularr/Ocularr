using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkOwnerFixture : DbTest<WorkRepository, Work>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());
        }

        private Series GivenSeries(SeriesType seriesType, DateTime added)
        {
            var series = Builder<Series>.CreateNew()
                                        .With(s => s.ForeignSeriesId = Guid.NewGuid())
                                        .With(s => s.SeriesType = seriesType)
                                        .With(s => s.Added = added)
                                        .With(s => s.Tags = new HashSet<int>())
                                        .BuildNew();

            series.Id = Db.Insert(series).Id;

            return series;
        }

        private Work GivenWork(int firstSeriesId, params (int SeriesId, bool Monitored)[] links)
        {
            var work = Builder<Work>.CreateNew()
                                    .With(w => w.Id = 0)
                                    .With(w => w.SeriesId = firstSeriesId)
                                    .With(w => w.ForeignWorkId = Guid.NewGuid())
                                    .With(w => w.Kind = WorkKind.Chapter)
                                    .With(w => w.Monitored = true)
                                    .BuildNew();

            work = Subject.Insert(work);

            Subject.InsertLinks(links.Select(l => new Work { Id = work.Id, SeriesId = l.SeriesId, Monitored = l.Monitored }));

            return work;
        }

        [Test]
        public void should_get_shared_work_under_series_linked_after_magazine()
        {
            var magazine = GivenSeries(SeriesType.Magazine, DateTime.UtcNow.AddDays(-10));
            var series = GivenSeries(SeriesType.Manga, DateTime.UtcNow);
            var work = GivenWork(magazine.Id, (series.Id, true));

            Subject.Get(work.Id).SeriesId.Should().Be(series.Id);
        }

        [Test]
        public void should_prefer_earlier_added_series()
        {
            var later = GivenSeries(SeriesType.Manga, DateTime.UtcNow);
            var earlier = GivenSeries(SeriesType.Manga, DateTime.UtcNow.AddDays(-10));
            var work = GivenWork(later.Id, (earlier.Id, true));

            Subject.Get(work.Id).SeriesId.Should().Be(earlier.Id);
            Subject.Get(new[] { work.Id }).Single().SeriesId.Should().Be(earlier.Id);
        }

        [Test]
        public void should_prefer_monitored_free_tie_by_series_id()
        {
            var added = DateTime.UtcNow.AddDays(-1);
            var first = GivenSeries(SeriesType.Manga, added);
            var second = GivenSeries(SeriesType.Manga, added);
            var work = GivenWork(second.Id, (first.Id, false));

            Subject.Get(work.Id).SeriesId.Should().Be(first.Id);
            Subject.Get(work.Id).Monitored.Should().BeFalse();
        }

        [Test]
        public void should_keep_link_without_series_row()
        {
            var series = GivenSeries(SeriesType.Magazine, DateTime.UtcNow);
            var work = GivenWork(series.Id + 100, (series.Id, true));

            Subject.Get(work.Id).SeriesId.Should().Be(series.Id);
        }

        [Test]
        public void should_order_series_and_pick_owner_row_alike()
        {
            var added = DateTime.UtcNow;
            var magazine = new Series { Id = 1, SeriesType = SeriesType.Magazine, Added = added.AddDays(-5) };
            var later = new Series { Id = 2, SeriesType = SeriesType.Manga, Added = added };
            var earlier = new Series { Id = 3, SeriesType = SeriesType.Manga, Added = added.AddDays(-1) };
            var all = new[] { magazine, later, earlier };

            all.OrderByOwner().Select(s => s.Id).Should().Equal(3, 2, 1);

            var rows = new[] { new Work { Id = 7, SeriesId = 9 }, new Work { Id = 7, SeriesId = 1 }, new Work { Id = 7, SeriesId = 2 } };

            WorkOwner.PickOwner(rows, all.ToDictionary(s => s.Id)).SeriesId.Should().Be(2);
        }
    }
}
