using System;
using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class RefreshWorkSeriesFixture : RefreshWorkDbTestBase
    {
        private readonly Guid _chapter = Guid.NewGuid();
        private readonly Guid _linkedSeries = Guid.NewGuid();

        private void Refresh(Guid? foreignSeriesId, Series series = null)
        {
            series ??= _series;

            Subject.RefreshWorks(series, new SeriesInfo
            {
                Series = series,
                Works = new List<Work> { new() { ForeignWorkId = _chapter, ForeignSeriesId = foreignSeriesId, Kind = WorkKind.Chapter, Number = 1, Title = "Chapter 1" } }
            });
        }

        [Test]
        public void should_store_series_of_referenced_work()
        {
            Refresh(_linkedSeries);

            Mocker.Resolve<IWorkRepository>().FindByForeignWorkIds(new[] { _chapter }).Should().ContainSingle().Which.ForeignSeriesId.Should().Be(_linkedSeries);
        }

        [Test]
        public void should_update_series_of_stored_work()
        {
            Refresh(null);
            Refresh(_linkedSeries);

            Mocker.Resolve<IWorkRepository>().FindByForeignWorkIds(new[] { _chapter }).Should().ContainSingle().Which.ForeignSeriesId.Should().Be(_linkedSeries);
        }

        [Test]
        public void should_keep_series_of_shared_work_when_its_own_series_is_added()
        {
            var linkedSeries = new Series { Id = 2, ForeignSeriesId = _linkedSeries };

            Refresh(_linkedSeries);
            Refresh(_linkedSeries, linkedSeries);

            Mocker.Resolve<IWorkRepository>().FindByForeignWorkIds(new[] { _chapter }).Should().ContainSingle().Which.ForeignSeriesId.Should().Be(_linkedSeries);
        }
    }
}
