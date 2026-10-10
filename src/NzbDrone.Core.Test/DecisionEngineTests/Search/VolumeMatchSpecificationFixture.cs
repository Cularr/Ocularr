using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications.Search;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests.Search
{
    [TestFixture]
    public class VolumeMatchSpecificationFixture : CoreTest<VolumeMatchSpecification>
    {
        private bool IsAccepted(List<int> volumeNumbers, int searchedVolume)
        {
            var remoteWork = new RemoteWork { ParsedWorkInfo = new ParsedWorkInfo { VolumeNumbers = volumeNumbers, FullVolume = true } };
            var information = new ReleaseDecisionInformation(false, new VolumeSearchCriteria { VolumeNumber = searchedVolume });

            return Subject.IsSatisfiedBy(remoteWork, information).Accepted;
        }

        [Test]
        public void should_accept_matching_single_volume()
        {
            IsAccepted([3], 3).Should().BeTrue();
        }

        [Test]
        public void should_reject_other_single_volume()
        {
            IsAccepted([1], 3).Should().BeFalse();
        }

        [Test]
        public void should_accept_multi_volume_pack_containing_searched_volume()
        {
            IsAccepted([1, 2, 3, 4, 5, 6, 7], 3).Should().BeTrue();
        }

        [Test]
        public void should_reject_multi_volume_pack_without_searched_volume()
        {
            IsAccepted([1, 2, 3, 4, 5, 6, 7], 9).Should().BeFalse();
        }
    }
}
