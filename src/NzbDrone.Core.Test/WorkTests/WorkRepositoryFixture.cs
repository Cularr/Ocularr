using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkRepositoryFixture : DbTest<WorkRepository, Work>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());
        }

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
        public void should_store_titles_with_language_ids()
        {
            var work = GivenWork(1, 1m);
            work.MainTitle = "Plain";
            work.Titles = new List<WorkTitle> { new() { Language = Language.German, Title = "Deutsch", AlsoIn = new List<Language> { Language.French } } };

            Subject.Insert(work);

            using (var connection = Mocker.Resolve<IMainDatabase>().OpenConnection())
            {
                connection.QuerySingle<string>("SELECT \"Titles\" FROM \"Works\"").Should().Contain($"\"language\": {Language.German.Id}");
            }

            var stored = Subject.Get(work.Id);

            stored.MainTitle.Should().Be("Plain");
            stored.Titles.Should().ContainSingle(t => t.Language == Language.German && t.Title == "Deutsch" && t.AlsoIn.Single() == Language.French);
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
        public void should_find_more_foreign_ids_than_one_statement_allows()
        {
            var work = GivenWork(1, 1m);
            Subject.Insert(work);

            var ids = Enumerable.Range(0, 40000).Select(_ => Guid.NewGuid()).Append(work.ForeignWorkId).ToList();

            Subject.FindByForeignWorkIds(ids).Select(w => w.Id).Should().Equal(work.Id);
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

        private Work GivenSharedWork()
        {
            var work = GivenWork(1, 823m);
            work.Monitored = true;
            work.VolumeNumber = 84;
            Subject.Insert(work);

            Subject.InsertLinks(new[] { new Work { Id = work.Id, SeriesId = 2, Monitored = false, VolumeNumber = 2016 } });

            return work;
        }

        [Test]
        public void should_return_shared_work_in_each_series_with_its_own_series_values()
        {
            var work = GivenSharedWork();

            Subject.GetBySeriesId(1).Should().ContainSingle(w => w.Id == work.Id && w.SeriesId == 1 && w.Monitored && w.VolumeNumber == 84);
            Subject.GetBySeriesId(2).Should().ContainSingle(w => w.Id == work.Id && w.SeriesId == 2 && !w.Monitored && w.VolumeNumber == 2016);
            Db.All<Work>().Should().ContainSingle();
        }

        [Test]
        public void should_set_monitored_only_in_the_given_series()
        {
            var work = GivenSharedWork();

            Subject.SetMonitored(2, new[] { work.Id }, true);
            Subject.SetMonitored(1, new[] { work.Id }, false);

            Subject.GetBySeriesId(1).Single().Monitored.Should().BeFalse();
            Subject.GetBySeriesId(2).Single().Monitored.Should().BeTrue();
        }

        [Test]
        public void should_keep_shared_work_until_its_last_series_is_deleted()
        {
            var work = GivenSharedWork();

            Subject.DeleteBySeriesId(2);

            Subject.GetBySeriesId(1).Should().ContainSingle(w => w.Id == work.Id);
            Subject.GetBySeriesId(2).Should().BeEmpty();

            Subject.DeleteBySeriesId(1);

            Db.All<Work>().Should().BeEmpty();
        }
    }
}
