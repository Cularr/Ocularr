using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.TvTests.SeriesServiceTests
{
    [TestFixture]
    public class FindByTitleInexactFixture : CoreTest<SeriesService>
    {
        private void GivenSeries(params Series[] series)
        {
            Mocker.GetMock<ISeriesRepository>()
                .Setup(s => s.FindByTitleInexact(It.IsAny<string>()))
                .Returns(new List<Series>(series));
        }

        [Test]
        public void should_return_series_when_multiple_match_only_by_original_title()
        {
            var first = new Series { Title = "Translated One", CleanTitle = "translatedone", CleanOriginalTitle = "kaguya" };
            var second = new Series { Title = "Translated Two", CleanTitle = "translatedtwo", CleanOriginalTitle = "railgun" };

            GivenSeries(first, second);

            Subject.FindByTitleInexact("Kaguya Railgun 1080p").Should().Be(first);
        }

        [Test]
        public void should_prefer_leftmost_match_across_title_and_original_title()
        {
            var first = new Series { Title = "Railgun", CleanTitle = "railgun" };
            var second = new Series { Title = "Translated", CleanTitle = "translated", CleanOriginalTitle = "kaguya" };

            GivenSeries(first, second);

            Subject.FindByTitleInexact("Kaguya Railgun 1080p").Should().Be(second);
        }

        [Test]
        public void should_return_null_when_no_candidate_title_is_contained()
        {
            var first = new Series { Title = "Attack on Titan", CleanTitle = "attackontitan" };
            var second = new Series { Title = "Titan", CleanTitle = "titan" };

            GivenSeries(first, second);

            Subject.FindByTitleInexact("Berserk v01").Should().BeNull();
        }
    }
}
