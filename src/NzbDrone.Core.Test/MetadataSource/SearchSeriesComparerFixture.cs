using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource
{
    [TestFixture]
    public class SearchSeriesComparerFixture : CoreTest
    {
        private List<Series> _series;

        [SetUp]
        public void Setup()
        {
            _series = new List<Series>();
        }

        private void WithSeries(string title)
        {
            _series.Add(new Series { Title = title });
        }

        [Test]
        public void should_prefer_the_series_title_over_other_series_when_searching_for_the_series_title()
        {
            WithSeries("Other Series");
            WithSeries("The Series Title");

            _series.Sort(new SearchSeriesComparer("the series title"));

            _series.First().Title.Should().Be("The Series Title");
        }

        [Test]
        public void should_prefer_the_series_title_over_other_series_when_searching_for_series_title()
        {
            WithSeries("Other Series");
            WithSeries("The Series Title");

            _series.Sort(new SearchSeriesComparer("series title"));

            _series.First().Title.Should().Be("The Series Title");
        }

        [Test]
        public void should_prefer_series_title_over_the_series_title_when_searching_for_series_title()
        {
            WithSeries("The Series Title");
            WithSeries("Series Title");

            _series.Sort(new SearchSeriesComparer("series title"));

            _series.First().Title.Should().Be("Series Title");
        }

        [Test]
        public void should_prefer_the_series_title_over_series_title_when_searching_for_the_series_title()
        {
            WithSeries("Series Title");
            WithSeries("The Series Title");

            _series.Sort(new SearchSeriesComparer("the series title"));

            _series.First().Title.Should().Be("The Series Title");
        }
    }
}
