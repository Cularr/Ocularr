using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore
{
    [TestFixture]
    public class BuilderExtensionsFixture : DbTest
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = Db.Insert(new Series { Title = "Series Title", CleanTitle = "seriestitle", SortTitle = "series title", TitleSlug = "series-title", Path = "/series/series-title", ForeignSeriesId = Guid.NewGuid(), QualityProfileId = 1 });

            Db.Insert(new WorkFile { SeriesId = _series.Id, RelativePath = "c823.cbz", Quality = new QualityModel(Quality.ScanLQ), Languages = new List<Language>() });
        }

        private List<Series> Query(SqlBuilder builder)
        {
            var joined = new List<Series>();

            Mocker.Resolve<IMainDatabase>().QueryJoined<WorkFile, Series>(builder, (file, series) =>
            {
                joined.Add(series);
                return file;
            }).ToList();

            return joined;
        }

        [Test]
        public void should_keep_values_of_typed_join()
        {
            var seriesId = _series.Id;
            var database = Mocker.Resolve<IMainDatabase>();

            Query(new SqlBuilder(database.DatabaseType).Join<WorkFile, Series>((f, s) => f.SeriesId == s.Id && s.Id == seriesId))
                .Should().ContainSingle(s => s.Id == seriesId);
        }

        [Test]
        public void should_keep_values_of_typed_left_join()
        {
            var otherSeriesId = _series.Id + 1;
            var database = Mocker.Resolve<IMainDatabase>();

            Query(new SqlBuilder(database.DatabaseType).LeftJoin<WorkFile, Series>((f, s) => f.SeriesId == s.Id && s.Id == otherSeriesId))
                .Should().ContainSingle(s => s == null);
        }
    }
}
