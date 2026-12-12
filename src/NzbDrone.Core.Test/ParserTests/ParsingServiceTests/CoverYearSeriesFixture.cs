using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class CoverYearSeriesFixture : CoreTest<ParsingService>
    {
        private Series _series1940;
        private Series _series2011;
        private Series _series2016;

        [SetUp]
        public void Setup()
        {
            _series1940 = GivenSeries(1, 1940, (1m, "1940-04-25"), (50m, "1948-10-13"));
            _series2011 = GivenSeries(2, 2011, (1m, "2011-09-21"));
            _series2016 = GivenSeries(3, 2016, (1m, "2016-06-15"), (50m, "2018-07-04"));

            Mocker.GetMock<IAlternativeTitleService>()
                  .Setup(s => s.FindSeriesIdsByCleanTitles(It.IsAny<List<string>>()))
                  .Returns(new List<int>());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Series>());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>(), It.IsAny<int>()))
                  .Returns(new List<Series>());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle("Series Title"))
                  .Returns(new List<Series> { _series1940, _series2011, _series2016 });
        }

        private Series GivenSeries(int id, int year, params (decimal Number, string ReleaseDate)[] issues)
        {
            var series = new Series { Id = id, Title = "Series Title", CleanTitle = "seriestitle", Year = year, SeriesType = SeriesType.Comic, ForeignSeriesId = Guid.NewGuid() };
            var works = new SeriesWorks();

            foreach (var (number, releaseDate) in issues)
            {
                works.Works.Add(new Work { Id = (id * 1000) + (int)number, SeriesId = id, Kind = WorkKind.Chapter, Number = number, ReleaseDate = releaseDate, CountType = WorkCountType.Main });
            }

            Mocker.GetMock<IWorkService>().Setup(s => s.GetSeriesWorks(id)).Returns(works);

            return series;
        }

        private RemoteWork MapIssueWithOnlySeries(Series series)
        {
            Mocker.GetMock<ISeriesService>().Setup(s => s.FindAllByTitle(series.Title)).Returns(new List<Series> { series });
            Mocker.GetMock<ISeriesService>().Setup(s => s.FindAllByTitle(series.Title, series.Year)).Returns(new List<Series> { series });

            return Subject.Map(Parser.Parser.ParseTitle("Series Title (2016) Volume 03 Issue 001.cbz"), Guid.Empty);
        }

        [Test]
        public void should_not_map_issue_to_the_only_series_when_run_year_differs()
        {
            MapIssueWithOnlySeries(_series2011).Series.Should().BeNull();
        }

        [Test]
        public void should_map_issue_to_the_only_series_when_run_year_matches()
        {
            var remoteWork = MapIssueWithOnlySeries(_series2016);

            remoteWork.Series.Should().Be(_series2016);
            remoteWork.Works.Should().ContainSingle().Which.Number.Should().Be(1);
        }

        [TestCase("Series Title 050 (2018) (Digital) (Zone-Empire).cbr", 3)]
        [TestCase("Series Title 050 (1948) (Digital).cbr", 1)]
        [TestCase("Series Title 001 (2011) (Digital) (Zone-Empire).cbr", 2)]
        [TestCase("Series Title 001 (2016) (Digital) (Zone-Empire).cbr", 3)]
        public void should_pick_the_series_whose_issue_fits_the_cover_year(string title, int seriesId)
        {
            Subject.GetSeriesMatch(title).Series.Id.Should().Be(seriesId);
        }

        [Test]
        public void should_map_release_to_the_series_whose_issue_fits_the_cover_year()
        {
            var remoteWork = Subject.Map(Parser.Parser.ParseTitle("Series Title 050 (2018) (Digital) (Zone-Empire).cbr"), Guid.Empty);

            remoteWork.Series.Should().Be(_series2016);
        }

        [TestCase("Series Title 050 (Digital) (Zone-Empire).cbr")]
        [TestCase("Series Title 050 (2030) (Digital) (Zone-Empire).cbr")]
        public void should_keep_series_ambiguous_without_a_fitting_cover_year(string title)
        {
            var result = Subject.GetSeriesMatch(title);

            result.Series.Should().BeNull();
            result.AmbiguousSeries.Should().HaveCount(3);
        }

        [Test]
        public void should_not_use_cover_year_for_manga()
        {
            _series2016.SeriesType = SeriesType.Manga;
            _series1940.SeriesType = SeriesType.Manga;
            _series2011.SeriesType = SeriesType.Manga;

            Subject.GetSeriesMatch("Series Title 050 (2018) (Digital) (Zone-Empire).cbr").Series.Should().BeNull();
        }
    }
}
