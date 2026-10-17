using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Parser;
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
        }

        [Test]
        public void should_use_passed_in_title_when_it_cannot_be_parsed()
        {
            const string title = "30 Stone";

            Subject.GetSeries(title);

            Mocker.GetMock<ISeriesService>()
                  .Verify(s => s.FindByTitle(title), Times.Once());
        }

        [Test]
        public void should_use_parsed_series_title()
        {
            const string title = "30.Stone.v01.Ch.001.Scan.HD";

            Subject.GetSeries(title);

            Mocker.GetMock<ISeriesService>()
                  .Verify(s => s.FindByTitle(Parser.Parser.ParseTitle(title).SeriesTitle), Times.Once());
        }

        [Test]
        public void should_fallback_to_title_without_year_and_year_when_title_lookup_fails()
        {
            const string title = "Comic.2004.v01.Ch.001.Scan.HD";
            var parsedWorkInfo = Parser.Parser.ParseTitle(title);

            Subject.GetSeries(title);

            Mocker.GetMock<ISeriesService>()
                  .Verify(s => s.FindByTitle(parsedWorkInfo.SeriesTitleInfo.TitleWithoutYear,
                                             parsedWorkInfo.SeriesTitleInfo.Year),
                      Times.Once());
        }

        [Test]
        public void should_parse_concatenated_title()
        {
            var series = new Series { Id = 7, ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000100") };
            Mocker.GetMock<ISeriesService>().Setup(v => v.FindByTitle("Welcome")).Returns(series);
            Mocker.GetMock<ISeriesService>().Setup(v => v.GetSeries(7)).Returns(series);
            Mocker.GetMock<IAlternativeTitleService>().Setup(v => v.FindSeriesIdsByCleanTitles(new List<string> { "mairimashita" })).Returns(new List<int> { 7 });

            var result = Subject.GetSeries("Welcome (Mairimashita).v01.Ch.001.Retail.HD-Viva");

            result.Should().NotBeNull();
            result.ForeignSeriesId.Should().Be(new Guid("00000000-0000-0000-0000-000000000100"));
        }
    }
}
