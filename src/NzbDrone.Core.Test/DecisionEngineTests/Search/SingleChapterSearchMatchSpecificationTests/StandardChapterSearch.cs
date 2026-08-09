using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications.Search;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.DecisionEngineTests.Search.SingleChapterSearchMatchSpecificationTests
{
    [TestFixture]
    public class StandardChapterSearch : TestBase<SingleChapterSearchMatchSpecification>
    {
        private RemoteWork _remoteWork = new();
        private SingleChapterSearchCriteria _searchCriteria = new();
        private ReleaseDecisionInformation _information;

        [SetUp]
        public void Setup()
        {
            _remoteWork.ParsedWorkInfo = new ParsedWorkInfo();
            _remoteWork.ParsedWorkInfo.VolumeNumber = 5;
            _remoteWork.ParsedWorkInfo.ChapterNumbers = new decimal[] { 1 };

            _searchCriteria.VolumeNumber = 5;
            _searchCriteria.ChapterNumber = 1;
            _information = new ReleaseDecisionInformation(false, _searchCriteria);
        }

        [Test]
        public void should_return_false_if_volume_does_not_match()
        {
            _remoteWork.ParsedWorkInfo.VolumeNumber = 10;

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_full_volume_result_for_single_chapter_search()
        {
            _remoteWork.ParsedWorkInfo.ChapterNumbers = Array.Empty<decimal>();

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_chapter_number_does_not_match_search_criteria()
        {
            _remoteWork.ParsedWorkInfo.ChapterNumbers = new decimal[] { 2 };

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_full_volume_result_for_full_volume_search()
        {
            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_absolute_chapter_release_without_volume()
        {
            _remoteWork.ParsedWorkInfo.VolumeNumber = 0;
            _remoteWork.ParsedWorkInfo.ChapterNumbers = Array.Empty<decimal>();
            _remoteWork.ParsedWorkInfo.AbsoluteChapterNumbers = new decimal[] { 377 };
            _searchCriteria.VolumeNumber = 41;
            _searchCriteria.ChapterNumber = 377;

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_other_absolute_chapter_release_without_volume()
        {
            _remoteWork.ParsedWorkInfo.VolumeNumber = 0;
            _remoteWork.ParsedWorkInfo.ChapterNumbers = Array.Empty<decimal>();
            _remoteWork.ParsedWorkInfo.AbsoluteChapterNumbers = new decimal[] { 376 };
            _searchCriteria.ChapterNumber = 377;

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeFalse();
        }
    }
}
