using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ComicTests.SeriesServiceTests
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
            var first = new Series { Title = "Translated One", CleanTitle = "translatedone", CleanOriginalTitle = "otherseries" };
            var second = new Series { Title = "Translated Two", CleanTitle = "translatedtwo", CleanOriginalTitle = "thirdseries" };

            GivenSeries(first, second);

            Subject.FindByTitleInexact("Other Series Third Series 1080p").Should().Be(first);
        }

        [Test]
        public void should_prefer_leftmost_match_across_title_and_original_title()
        {
            var first = new Series { Title = "Third Series", CleanTitle = "thirdseries" };
            var second = new Series { Title = "Translated", CleanTitle = "translated", CleanOriginalTitle = "otherseries" };

            GivenSeries(first, second);

            Subject.FindByTitleInexact("Other Series Third Series 1080p").Should().Be(second);
        }

        [Test]
        public void should_return_null_when_no_candidate_title_is_contained()
        {
            var first = new Series { Title = "Series Title", CleanTitle = "seriestitle" };
            var second = new Series { Title = "Other Series", CleanTitle = "otherseries" };

            GivenSeries(first, second);

            Subject.FindByTitleInexact("Third Series v01").Should().BeNull();
        }

        [Test]
        public void should_return_longest_match_when_multiple_series_match()
        {
            var longest = new Series { Id = 2, Title = "Show Extra", CleanTitle = "showextra" };

            GivenSeries(new Series { Id = 1, Title = "Show", CleanTitle = "show" }, longest);

            Subject.FindByTitleInexact("Show.Extra.Special.Title").Should().Be(longest);
        }

        [Test]
        public void should_return_series_when_its_title_and_original_title_are_the_same()
        {
            var match = new Series { Id = 2, Title = "Show Extra", CleanTitle = "showextra", CleanOriginalTitle = "showextra" };

            GivenSeries(new Series { Id = 1, Title = "Show", CleanTitle = "show" }, match);

            Subject.FindByTitleInexact("Show.Extra.Special.Title").Should().Be(match);
        }

        [Test]
        public void should_return_null_when_multiple_series_match_equally()
        {
            GivenSeries(new Series { Id = 1, Title = "Show", CleanTitle = "show" },
                        new Series { Id = 2, Title = "Show", CleanTitle = "show" });

            Subject.FindByTitleInexact("Show.Special.Title").Should().BeNull();
        }

        [Test]
        public void should_return_all_series_that_match_equally()
        {
            var first = new Series { Id = 1, Title = "Show", CleanTitle = "show" };
            var second = new Series { Id = 2, Title = "Show", CleanTitle = "show" };

            GivenSeries(first, second, new Series { Id = 3, Title = "Show Extra", CleanTitle = "showextraspecial" });

            Subject.FindAllByTitleInexact("Show.Special.Title").Should().BeEquivalentTo(new[] { first, second });
        }
    }
}
