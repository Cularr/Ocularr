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
        private void GivenCandidates(params Series[] series)
        {
            Mocker.GetMock<ISeriesRepository>()
                  .Setup(s => s.FindByTitleInexact(It.IsAny<string>()))
                  .Returns(new List<Series>(series));
        }

        [Test]
        public void should_rank_series_matched_only_by_original_title()
        {
            GivenCandidates(new Series { Id = 1, CleanTitle = "attackontitan", CleanOriginalTitle = "shingekinokyojin" },
                            new Series { Id = 2, CleanTitle = "titan", CleanOriginalTitle = "shingeki" });

            Subject.FindByTitleInexact("Shingeki no Kyojin v01").Id.Should().Be(1);
        }

        [Test]
        public void should_prefer_leftmost_original_title_over_later_clean_title()
        {
            GivenCandidates(new Series { Id = 1, CleanTitle = "attackontitan", CleanOriginalTitle = "shingekinokyojin" },
                            new Series { Id = 2, CleanTitle = "titan", CleanOriginalTitle = null });

            Subject.FindByTitleInexact("Shingeki no Kyojin Titan v01").Id.Should().Be(1);
        }

        [Test]
        public void should_return_null_when_no_candidate_title_is_contained()
        {
            GivenCandidates(new Series { Id = 1, CleanTitle = "attackontitan", CleanOriginalTitle = null },
                            new Series { Id = 2, CleanTitle = "titan", CleanOriginalTitle = null });

            Subject.FindByTitleInexact("Berserk v01").Should().BeNull();
        }
    }
}
