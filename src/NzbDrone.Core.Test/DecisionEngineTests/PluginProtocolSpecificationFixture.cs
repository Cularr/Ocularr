using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.IndexerTests.Protocols;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class PluginProtocolSpecificationFixture : CoreTest<ProtocolSpecification>
    {
        private RemoteWork _remoteWork;
        private DelayProfile _delayProfile;

        [SetUp]
        public void Setup()
        {
            _remoteWork = new RemoteWork { Release = new ReleaseInfo { DownloadProtocol = SuwayomiTestProtocol.Suwayomi }, Series = new Series() };
            _delayProfile = new DelayProfile();

            Mocker.GetMock<IDelayProfileService>()
                  .Setup(s => s.BestForTags(It.IsAny<HashSet<int>>()))
                  .Returns(_delayProfile);
        }

        [TestCase(true, true)]
        [TestCase(false, false)]
        public void should_follow_delay_profile_for_plugin_protocol(bool allowed, bool accepted)
        {
            _delayProfile.Items.Add(new DelayProfileProtocolItem { Protocol = SuwayomiTestProtocol.Suwayomi, Allowed = allowed });

            var decision = Subject.IsSatisfiedBy(_remoteWork, new());

            decision.Accepted.Should().Be(accepted);
        }

        [Test]
        public void should_reject_protocol_missing_from_delay_profile()
        {
            var decision = Subject.IsSatisfiedBy(_remoteWork, new());

            decision.Accepted.Should().BeFalse();
            decision.Message.Should().Be("Suwayomi is not enabled for this series");
        }
    }
}
