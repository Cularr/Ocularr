using System;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkRepositoryFixture : DbTest<WorkRepository, Work>
    {
        private Work GivenWork(int seriesId, decimal? number)
        {
            return Builder<Work>.CreateNew()
                .With(w => w.Id = 0)
                .With(w => w.SeriesId = seriesId)
                .With(w => w.ForeignWorkId = Guid.NewGuid())
                .With(w => w.Kind = WorkKind.Chapter)
                .With(w => w.Number = number)
                .Build();
        }

        [Test]
        public void should_round_trip_decimal_number_and_foreign_id()
        {
            var work = GivenWork(1, 7.5m);

            Subject.Insert(work);

            var stored = Subject.Get(work.Id);

            stored.Number.Should().Be(7.5m);
            stored.ForeignWorkId.Should().Be(work.ForeignWorkId);
            stored.Kind.Should().Be(WorkKind.Chapter);
        }

        [Test]
        public void should_store_null_number()
        {
            var work = GivenWork(1, null);
            work.NumberLabel = "Bonus";

            Subject.Insert(work);

            var stored = Subject.Get(work.Id);

            stored.Number.Should().BeNull();
            stored.NumberLabel.Should().Be("Bonus");
        }

        [Test]
        public void should_only_return_works_of_series()
        {
            Subject.Insert(GivenWork(1, 1m));
            Subject.Insert(GivenWork(1, 2m));
            Subject.Insert(GivenWork(2, 1m));

            Subject.GetBySeriesId(1).Select(w => w.Number).Should().BeEquivalentTo(new decimal?[] { 1m, 2m });
        }

        [Test]
        public void should_delete_by_series()
        {
            Subject.Insert(GivenWork(1, 1m));
            Subject.Insert(GivenWork(2, 1m));

            Subject.DeleteBySeriesId(1);

            Subject.All().Should().OnlyContain(w => w.SeriesId == 2);
        }
    }
}
