using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class CoverYearSpecificationFixture : CoreTest<CoverYearSpecification>
    {
        private RemoteWork GivenRelease(string title, string workReleaseDate, SeriesType seriesType = SeriesType.Comic)
        {
            return new RemoteWork
            {
                ParsedWorkInfo = Parser.Parser.ParseTitle(title),
                Series = new Series { Title = "Series Title", Year = 2016, SeriesType = seriesType },
                Works = new List<Work> { new Work { Kind = WorkKind.Chapter, Number = 50, ReleaseDate = workReleaseDate } }
            };
        }

        [TestCase("Series Title 050 (2018) (Digital) (Zone-Empire).cbr")]
        [TestCase("Series Title 050 (2017) (Digital) (Zone-Empire).cbr")]
        [TestCase("Series Title 050 (2019) (Digital) (Zone-Empire).cbr")]
        [TestCase("Series Title 050 (2016) (Digital) (Zone-Empire).cbr")]
        [TestCase("Series Title 050 (Digital) (Zone-Empire).cbr")]
        public void should_accept_release_whose_cover_year_fits_the_issue_or_series(string title)
        {
            Subject.IsSatisfiedBy(GivenRelease(title, "2018-07-04"), new()).Accepted.Should().BeTrue();
        }

        [TestCase("Series Title 050 (1948) (Digital).cbr")]
        [TestCase("Series Title 050 (2021) (Digital) (Zone-Empire).cbr")]
        public void should_reject_release_from_another_run(string title)
        {
            Subject.IsSatisfiedBy(GivenRelease(title, "2018-07-04"), new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_when_issue_has_no_release_date()
        {
            Subject.IsSatisfiedBy(GivenRelease("Series Title 050 (1948) (Digital).cbr", null), new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_check_manga()
        {
            Subject.IsSatisfiedBy(GivenRelease("Series Title 265 (2024) (Digital) (danke-Empire)", "2018-07-04", SeriesType.Manga), new()).Accepted.Should().BeTrue();
        }
    }
}
