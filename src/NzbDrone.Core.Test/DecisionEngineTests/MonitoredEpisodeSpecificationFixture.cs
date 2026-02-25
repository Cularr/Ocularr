using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications.RssSync;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]

    public class MonitoredChapterSpecificationFixture : CoreTest<MonitoredChapterSpecification>
    {
        private MonitoredChapterSpecification _monitoredChapterSpecification;

        private RemoteChapter _parseResultMulti;
        private RemoteChapter _parseResultSingle;
        private Series _fakeSeries;
        private Chapter _firstChapter;
        private Chapter _secondChapter;

        [SetUp]
        public void Setup()
        {
            _monitoredChapterSpecification = Mocker.Resolve<MonitoredChapterSpecification>();

            _fakeSeries = Builder<Series>.CreateNew()
                .With(c => c.Monitored = true)
                .Build();

            _firstChapter = new Chapter { Monitored = true };
            _secondChapter = new Chapter { Monitored = true };

            var singleChapterList = new List<Chapter> { _firstChapter };
            var doubleChapterList = new List<Chapter> { _firstChapter, _secondChapter };

            _parseResultMulti = new RemoteChapter
            {
                Series = _fakeSeries,
                Chapters = doubleChapterList
            };

            _parseResultSingle = new RemoteChapter
            {
                Series = _fakeSeries,
                Chapters = singleChapterList
            };
        }

        private void WithFirstChapterUnmonitored()
        {
            _firstChapter.Monitored = false;
        }

        private void WithSecondChapterUnmonitored()
        {
            _secondChapter.Monitored = false;
        }

        [Test]
        public void setup_should_return_monitored_chapter_should_return_true()
        {
            _monitoredChapterSpecification.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
            _monitoredChapterSpecification.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void not_monitored_series_should_be_skipped()
        {
            _fakeSeries.Monitored = false;
            _monitoredChapterSpecification.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void only_chapter_not_monitored_should_return_false()
        {
            WithFirstChapterUnmonitored();
            _monitoredChapterSpecification.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void both_chapters_not_monitored_should_return_false()
        {
            WithFirstChapterUnmonitored();
            WithSecondChapterUnmonitored();
            _monitoredChapterSpecification.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void only_first_chapter_not_monitored_should_return_false()
        {
            WithFirstChapterUnmonitored();
            _monitoredChapterSpecification.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void only_second_chapter_not_monitored_should_return_false()
        {
            WithSecondChapterUnmonitored();
            _monitoredChapterSpecification.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_for_single_chapter_search()
        {
            _fakeSeries.Monitored = false;
            _monitoredChapterSpecification.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new SingleChapterSearchCriteria())).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_chapter_is_monitored_for_volume_search()
        {
            _monitoredChapterSpecification.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new VolumeSearchCriteria())).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_chapter_is_not_monitored_for_volume_search()
        {
            WithFirstChapterUnmonitored();
            _monitoredChapterSpecification.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new VolumeSearchCriteria { MonitoredChaptersOnly = true })).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_chapter_is_not_monitored_and_monitoredChaptersOnly_flag_is_false()
        {
            WithFirstChapterUnmonitored();
            _monitoredChapterSpecification.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new SingleChapterSearchCriteria { MonitoredChaptersOnly = false })).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_chapter_is_not_monitored_and_monitoredChaptersOnly_flag_is_true()
        {
            WithFirstChapterUnmonitored();
            _monitoredChapterSpecification.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new SingleChapterSearchCriteria { MonitoredChaptersOnly = true })).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_all_chapters_are_not_monitored_for_volume_pack_release()
        {
            WithSecondChapterUnmonitored();
            _parseResultMulti.ParsedChapterInfo = new ParsedChapterInfo
                                                  {
                                                    FullVolume = true
                                                  };

            _monitoredChapterSpecification.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }
    }
}
