using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class ValidateParsedChapterInfoFixture : CoreTest
    {
        private ParsedChapterInfo _parsedChapterInfo;
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _parsedChapterInfo = Builder<ParsedChapterInfo>.CreateNew()
                                                           .With(p => p.ReleaseDate = null)
                                                           .Build();

            _series = Builder<Series>.CreateNew()
                                     .With(s => s.SeriesType = SeriesTypes.Standard)
                                     .Build();
        }

        private void GivenDailyParsedChapterInfo()
        {
            _parsedChapterInfo.ReleaseDate = "2018-05-21";
        }

        private void GivenDailySeries()
        {
            _series.SeriesType = SeriesTypes.Daily;
        }

        [Test]
        public void should_return_true_if_chapter_info_is_not_daily()
        {
            ValidateParsedChapterInfo.ValidateForSeriesType(_parsedChapterInfo, _series).Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_chapter_info_is_daily_for_daily_series()
        {
            GivenDailyParsedChapterInfo();
            GivenDailySeries();

            ValidateParsedChapterInfo.ValidateForSeriesType(_parsedChapterInfo, _series).Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_chapter_info_is_daily_for_standard_series()
        {
            GivenDailyParsedChapterInfo();

            ValidateParsedChapterInfo.ValidateForSeriesType(_parsedChapterInfo, _series).Should().BeFalse();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_log_warning_if_warnIfInvalid_is_false()
        {
            GivenDailyParsedChapterInfo();

            ValidateParsedChapterInfo.ValidateForSeriesType(_parsedChapterInfo, _series, false);
            ExceptionVerification.ExpectedWarns(0);
        }
    }
}
