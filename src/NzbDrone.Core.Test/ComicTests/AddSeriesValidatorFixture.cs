using System;
using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ComicTests
{
    [TestFixture]
    public class AddSeriesValidatorFixture : CoreTest<AddSeriesValidator>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetAllSeries())
                  .Returns(new List<Series>());
        }

        private static Series GivenSeries(SeriesType seriesType)
        {
            return new Series
            {
                ForeignSeriesId = Guid.NewGuid(),
                TitleSlug = "series-title",
                SeriesType = seriesType
            };
        }

        [Test]
        public void should_reject_novels()
        {
            Subject.Validate(GivenSeries(SeriesType.Novel)).Errors.Should().Contain(e => e.PropertyName == nameof(Series.SeriesType));
        }

        [Test]
        public void should_accept_manga()
        {
            Subject.Validate(GivenSeries(SeriesType.Manga)).Errors.Should().NotContain(e => e.PropertyName == nameof(Series.SeriesType));
        }
    }
}
