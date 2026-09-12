using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.IndexerTests.Protocols;

namespace NzbDrone.Core.Test.Profiles.Delay
{
    [TestFixture]
    public class DelayProfileProtocolFixture : CoreTest<DelayProfileService>
    {
        private DelayProfile _profile;

        [SetUp]
        public void Setup()
        {
            _profile = new DelayProfile { Id = 1 };

            Mocker.GetMock<IDownloadProtocolService>().Setup(s => s.All())
                  .Returns(new[] { DownloadProtocol.Usenet, DownloadProtocol.Torrent, SuwayomiTestProtocol.Suwayomi });
            Mocker.GetMock<IDelayProfileRepository>().Setup(r => r.All()).Returns(() => new List<DelayProfile> { _profile });
        }

        [Test]
        public void legacy_properties_should_read_and_write_items()
        {
            var profile = new DelayProfile { EnableUsenet = false, UsenetDelay = 10, TorrentDelay = 20, PreferredProtocol = DownloadProtocol.Torrent };

            profile.Items.Select(i => (i.Protocol, i.Allowed, i.Delay))
                   .Should().Equal((DownloadProtocol.Torrent, true, 20), (DownloadProtocol.Usenet, false, 10));
            profile.GetProtocolRank(DownloadProtocol.Torrent).Should().Be(0);
            profile.GetProtocolRank(SuwayomiTestProtocol.Suwayomi).Should().Be(int.MaxValue);
            profile.IsAllowedProtocol(SuwayomiTestProtocol.Suwayomi).Should().BeFalse();
        }

        [Test]
        public void should_append_new_protocols_enabled_on_startup()
        {
            Subject.Handle(new ApplicationStartedEvent());

            var item = _profile.Items.Last();
            item.Protocol.Should().Be(SuwayomiTestProtocol.Suwayomi);
            item.Allowed.Should().BeTrue();
            item.Delay.Should().Be(0);
            Mocker.GetMock<IDelayProfileRepository>().Verify(r => r.UpdateMany(It.Is<List<DelayProfile>>(l => l.Single() == _profile)), Times.Once());
        }

        [Test]
        public void should_keep_protocols_whose_plugin_is_gone()
        {
            var removed = new DownloadProtocol("Removed");
            _profile.Items.Add(new DelayProfileProtocolItem { Protocol = removed, Allowed = true, Delay = 15 });
            _profile.Items.Add(new DelayProfileProtocolItem { Protocol = SuwayomiTestProtocol.Suwayomi, Allowed = false });

            Subject.Handle(new ApplicationStartedEvent());

            _profile.Items.Should().ContainSingle(i => i.Protocol == removed && i.Delay == 15);
            _profile.IsAllowedProtocol(SuwayomiTestProtocol.Suwayomi).Should().BeFalse();
            Mocker.GetMock<IDelayProfileRepository>().Verify(r => r.UpdateMany(It.IsAny<List<DelayProfile>>()), Times.Never());
        }

        [Test]
        public void should_add_known_protocols_to_new_profile()
        {
            var profile = new DelayProfile();

            Subject.Add(profile);

            profile.HasProtocol(SuwayomiTestProtocol.Suwayomi).Should().BeTrue();
        }
    }
}
