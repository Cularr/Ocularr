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
    public class SequentialSearchFixture : TestBase<SingleChapterSearchMatchSpecification>
    {
        private readonly RemoteWork _remoteWork = new();
        private readonly SequentialChapterSearchCriteria _searchCriteria = new();
        private ReleaseDecisionInformation _information;

        [SetUp]
        public void Setup()
        {
            _remoteWork.ParsedWorkInfo = new ParsedWorkInfo();
            _information = new ReleaseDecisionInformation(false, _searchCriteria);
        }

        [Test]
        public void should_return_false_if_full_volume_result_for_single_chapter_search()
        {
            _remoteWork.ParsedWorkInfo.FullVolume = true;

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_volume_pack_contains_searched_chapter()
        {
            _remoteWork.ParsedWorkInfo.FullVolume = true;
            _remoteWork.ParsedWorkInfo.PackChapterNumbers = [148, 149, 150];
            _searchCriteria.ChapterNumber = 150;
            _searchCriteria.IsVolumeSearch = false;

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_volume_pack_spans_searched_decimal_chapter()
        {
            _remoteWork.ParsedWorkInfo.FullVolume = true;
            _remoteWork.ParsedWorkInfo.PackChapterNumbers = [148, 149, 150];
            _searchCriteria.ChapterNumber = 148.5m;
            _searchCriteria.IsVolumeSearch = false;

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_not_a_full_volume_result()
        {
            _remoteWork.ParsedWorkInfo.FullVolume = false;

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_full_volume_result_for_full_volume_search()
        {
            _remoteWork.ParsedWorkInfo.FullVolume = true;
            _searchCriteria.IsVolumeSearch = true;

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeTrue();
        }
    }
}
