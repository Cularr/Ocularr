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
        private readonly RemoteChapter _remoteChapter = new();
        private readonly SequentialChapterSearchCriteria _searchCriteria = new();
        private ReleaseDecisionInformation _information;

        [SetUp]
        public void Setup()
        {
            _remoteChapter.ParsedChapterInfo = new ParsedChapterInfo();
            _information = new ReleaseDecisionInformation(false, _searchCriteria);
        }

        [Test]
        public void should_return_false_if_full_volume_result_for_single_chapter_search()
        {
            _remoteChapter.ParsedChapterInfo.FullVolume = true;

            Subject.IsSatisfiedBy(_remoteChapter, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_not_a_full_volume_result()
        {
            _remoteChapter.ParsedChapterInfo.FullVolume = false;

            Subject.IsSatisfiedBy(_remoteChapter, _information).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_full_volume_result_for_full_volume_search()
        {
            _remoteChapter.ParsedChapterInfo.FullVolume = true;
            _searchCriteria.IsVolumeSearch = true;

            Subject.IsSatisfiedBy(_remoteChapter, _information).Accepted.Should().BeTrue();
        }
    }
}
