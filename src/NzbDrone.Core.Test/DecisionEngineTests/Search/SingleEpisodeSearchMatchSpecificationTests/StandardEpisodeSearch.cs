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
        private RemoteChapter _remoteChapter = new();
        private SingleChapterSearchCriteria _searchCriteria = new();
        private ReleaseDecisionInformation _information;

        [SetUp]
        public void Setup()
        {
            _remoteChapter.ParsedChapterInfo = new ParsedChapterInfo();
            _remoteChapter.ParsedChapterInfo.VolumeNumber = 5;
            _remoteChapter.ParsedChapterInfo.ChapterNumbers = new[] { 1 };
            _remoteChapter.MappedVolumeNumber = 5;

            _searchCriteria.VolumeNumber = 5;
            _searchCriteria.ChapterNumber = 1;
            _information = new ReleaseDecisionInformation(false, _searchCriteria);
        }

        [Test]
        public void should_return_false_if_volume_does_not_match()
        {
            _remoteChapter.ParsedChapterInfo.VolumeNumber = 10;
            _remoteChapter.MappedVolumeNumber = 10;

            Subject.IsSatisfiedBy(_remoteChapter, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_volume_matches_after_scenemapping()
        {
            _remoteChapter.ParsedChapterInfo.VolumeNumber = 10;
            _remoteChapter.MappedVolumeNumber = 5; // 10 -> 5 mapping
            _searchCriteria.VolumeNumber = 10; // searching by baka 5 = 10 scene

            Subject.IsSatisfiedBy(_remoteChapter, _information).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_volume_does_not_match_after_scenemapping()
        {
            _remoteChapter.ParsedChapterInfo.VolumeNumber = 10;
            _remoteChapter.MappedVolumeNumber = 6; // 9 -> 5 mapping
            _searchCriteria.VolumeNumber = 9; // searching by baka 5 = 9 scene

            Subject.IsSatisfiedBy(_remoteChapter, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_full_volume_result_for_single_chapter_search()
        {
            _remoteChapter.ParsedChapterInfo.ChapterNumbers = Array.Empty<int>();

            Subject.IsSatisfiedBy(_remoteChapter, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_chapter_number_does_not_match_search_criteria()
        {
            _remoteChapter.ParsedChapterInfo.ChapterNumbers = new[] { 2 };

            Subject.IsSatisfiedBy(_remoteChapter, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_full_volume_result_for_full_volume_search()
        {
            Subject.IsSatisfiedBy(_remoteChapter, _information).Accepted.Should().BeTrue();
        }
    }
}
