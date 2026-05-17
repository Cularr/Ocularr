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
    public class ValidateParsedWorkInfoFixture : CoreTest
    {
        private ParsedWorkInfo _parsedWorkInfo;
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _parsedWorkInfo = Builder<ParsedWorkInfo>.CreateNew()
                                                     .With(p => p.ReleaseDate = null)
                                                     .Build();

            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Ordering = Order.Hierarchical)
                                     .Build();
        }

        private void GivenDailyParsedWorkInfo()
        {
            _parsedWorkInfo.ReleaseDate = "2018-05-21";
        }

        private void GivenDailySeries()
        {
            _series.Ordering = Order.Chronological;
        }

        [Test]
        public void should_return_true_if_chapter_info_is_not_daily()
        {
            ValidateParsedWorkInfo.ValidateForSeriesType(_parsedWorkInfo, _series).Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_chapter_info_is_daily_for_daily_series()
        {
            GivenDailyParsedWorkInfo();
            GivenDailySeries();

            ValidateParsedWorkInfo.ValidateForSeriesType(_parsedWorkInfo, _series).Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_chapter_info_is_daily_for_standard_series()
        {
            GivenDailyParsedWorkInfo();

            ValidateParsedWorkInfo.ValidateForSeriesType(_parsedWorkInfo, _series).Should().BeFalse();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_log_warning_if_warnIfInvalid_is_false()
        {
            GivenDailyParsedWorkInfo();

            ValidateParsedWorkInfo.ValidateForSeriesType(_parsedWorkInfo, _series, false);
            ExceptionVerification.ExpectedWarns(0);
        }
    }
}
