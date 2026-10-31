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

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class GetSeriesFixture : CoreTest<ParsingService>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IAlternativeTitleService>()
                  .Setup(s => s.FindSeriesIdsByCleanTitles(It.IsAny<List<string>>()))
                  .Returns(new List<int>());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Series>());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>(), It.IsAny<int>()))
                  .Returns(new List<Series>());
        }

        [Test]
        public void should_use_passed_in_title_when_it_cannot_be_parsed()
        {
            const string title = "30 Stone";

            Subject.GetSeries(title);

            Mocker.GetMock<ISeriesService>()
                  .Verify(s => s.FindAllByTitle(title), Times.Once());
        }

        [Test]
        public void should_use_parsed_series_title()
        {
            const string title = "30.Stone.v01.Ch.001.Scan.HD";

            Subject.GetSeries(title);

            Mocker.GetMock<ISeriesService>()
                  .Verify(s => s.FindAllByTitle(Parser.Parser.ParseTitle(title).SeriesTitle), Times.Once());
        }

        [Test]
        public void should_fallback_to_title_without_year_and_year_when_title_lookup_fails()
        {
            const string title = "Comic.2004.v01.Ch.001.Scan.HD";
            var parsedWorkInfo = Parser.Parser.ParseTitle(title);

            Subject.GetSeries(title);

            Mocker.GetMock<ISeriesService>()
                  .Verify(s => s.FindAllByTitle(parsedWorkInfo.SeriesTitleInfo.TitleWithoutYear,
                                             parsedWorkInfo.SeriesTitleInfo.Year),
                      Times.Once());
        }

        [Test]
        public void should_report_ambiguous_series_when_title_matches_multiple_series()
        {
            var series = new Series { Id = 1, Title = "30 Stone", ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000100") };
            var otherSeries = new Series { Id = 2, Title = "30 Stone", ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000200") };

            Mocker.GetMock<ISeriesService>().Setup(v => v.FindAllByTitle("30 Stone")).Returns(new List<Series> { series, otherSeries });

            var result = Subject.GetSeriesMatch("30.Stone.v01.Ch.001.Scan.HD");

            result.Series.Should().BeNull();
            result.AmbiguousSeries.Should().BeEquivalentTo(new[] { series, otherSeries });
        }

        [Test]
        public void should_parse_concatenated_title()
        {
            var series = new Series { Id = 7, ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000100") };
            Mocker.GetMock<ISeriesService>().Setup(v => v.FindAllByTitle("Welcome")).Returns(new List<Series> { series });
            Mocker.GetMock<ISeriesService>().Setup(v => v.GetSeries(7)).Returns(series);
            Mocker.GetMock<IAlternativeTitleService>().Setup(v => v.FindSeriesIdsByCleanTitles(new List<string> { "mairimashita" })).Returns(new List<int> { 7 });

            var result = Subject.GetSeries("Welcome (Mairimashita).v01.Ch.001.Retail.HD-Viva");

            result.Should().NotBeNull();
            result.ForeignSeriesId.Should().Be(new Guid("00000000-0000-0000-0000-000000000100"));
        }

        [Test]
        public void should_report_title_match_type_when_matched_by_title()
        {
            var series = new Series { Id = 1, ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000100") };

            Mocker.GetMock<ISeriesService>().Setup(v => v.FindAllByTitle("30 Stone")).Returns(new List<Series> { series });

            var result = Subject.GetSeriesMatch("30.Stone.v01.Ch.001.Scan.HD");

            result.Series.Should().Be(series);
            result.MatchType.Should().Be(SeriesMatchType.Title);
        }
    }
}
