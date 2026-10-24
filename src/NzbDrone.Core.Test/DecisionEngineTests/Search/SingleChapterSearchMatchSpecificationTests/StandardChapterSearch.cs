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
        private readonly RemoteWork _remoteWork = new();
        private readonly SingleChapterSearchCriteria _searchCriteria = new();
        private ReleaseDecisionInformation _information;

        [SetUp]
        public void Setup()
        {
            _remoteWork.ParsedWorkInfo = new ParsedWorkInfo();
            _remoteWork.ParsedWorkInfo.VolumeNumbers = [5];
            _remoteWork.ParsedWorkInfo.ChapterNumbers = new decimal[] { 1 };

            _searchCriteria.VolumeNumber = 5;
            _searchCriteria.ChapterNumber = 1;
            _information = new ReleaseDecisionInformation(false, _searchCriteria);
        }

        [Test]
        public void should_return_false_if_volume_does_not_match()
        {
            _remoteWork.ParsedWorkInfo.VolumeNumbers = [10];

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_full_volume_result_for_single_chapter_search()
        {
            _remoteWork.ParsedWorkInfo.ChapterNumbers = Array.Empty<decimal>();

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_volume_pack_contains_searched_chapter()
        {
            _remoteWork.ParsedWorkInfo.VolumeNumbers = [1, 2, 3];
            _remoteWork.ParsedWorkInfo.ChapterNumbers = Array.Empty<decimal>();
            _remoteWork.ParsedWorkInfo.PackChapterNumbers = [148, 149, 150];
            _remoteWork.ParsedWorkInfo.FullVolume = true;
            _searchCriteria.VolumeNumber = 18;
            _searchCriteria.ChapterNumber = 150;

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_volume_pack_spans_searched_decimal_chapter()
        {
            _remoteWork.ParsedWorkInfo.VolumeNumbers = [1];
            _remoteWork.ParsedWorkInfo.ChapterNumbers = Array.Empty<decimal>();
            _remoteWork.ParsedWorkInfo.PackChapterNumbers = [10, 11, 12];
            _remoteWork.ParsedWorkInfo.FullVolume = true;
            _searchCriteria.VolumeNumber = 2;
            _searchCriteria.ChapterNumber = 10.5m;

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_volume_pack_does_not_contain_searched_chapter()
        {
            _remoteWork.ParsedWorkInfo.VolumeNumbers = [1, 2, 3];
            _remoteWork.ParsedWorkInfo.ChapterNumbers = Array.Empty<decimal>();
            _remoteWork.ParsedWorkInfo.PackChapterNumbers = [148, 149];
            _remoteWork.ParsedWorkInfo.FullVolume = true;
            _searchCriteria.VolumeNumber = 18;
            _searchCriteria.ChapterNumber = 150;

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
        public void should_reject_as_full_volume_if_searched_volume_is_within_multi_volume_pack_range()
        {
            _remoteWork.ParsedWorkInfo.VolumeNumbers = [1, 2, 3, 4, 5];
            _remoteWork.ParsedWorkInfo.ChapterNumbers = [];
            _remoteWork.ParsedWorkInfo.FullVolume = true;
            _searchCriteria.VolumeNumber = 3;

            var decision = Subject.IsSatisfiedBy(_remoteWork, _information);

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(DownloadRejectionReason.FullVolume);
        }

        [Test]
        public void should_reject_as_wrong_volume_if_searched_volume_is_outside_multi_volume_pack_range()
        {
            _remoteWork.ParsedWorkInfo.VolumeNumbers = [1, 2, 3, 4, 5];
            _remoteWork.ParsedWorkInfo.ChapterNumbers = [];
            _remoteWork.ParsedWorkInfo.FullVolume = true;
            _searchCriteria.VolumeNumber = 7;

            var decision = Subject.IsSatisfiedBy(_remoteWork, _information);

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(DownloadRejectionReason.WrongVolume);
        }

        [Test]
        public void should_accept_absolute_chapter_release_without_volume()
        {
            _remoteWork.ParsedWorkInfo.VolumeNumbers = [0];
            _remoteWork.ParsedWorkInfo.ChapterNumbers = Array.Empty<decimal>();
            _remoteWork.ParsedWorkInfo.AbsoluteChapterNumbers = new decimal[] { 377 };
            _searchCriteria.VolumeNumber = 41;
            _searchCriteria.ChapterNumber = 377;

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_other_absolute_chapter_release_without_volume()
        {
            _remoteWork.ParsedWorkInfo.VolumeNumbers = [0];
            _remoteWork.ParsedWorkInfo.ChapterNumbers = Array.Empty<decimal>();
            _remoteWork.ParsedWorkInfo.AbsoluteChapterNumbers = new decimal[] { 376 };
            _searchCriteria.ChapterNumber = 377;

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeFalse();
        }
    }
}
