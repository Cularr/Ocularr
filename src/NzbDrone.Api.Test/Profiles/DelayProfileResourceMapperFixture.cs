using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Profiles.Delay;
using Ocularr.Api.V1.Profiles.Delay;

namespace NzbDrone.Api.Test.Profiles
{
    [TestFixture]
    public class DelayProfileResourceMapperFixture
    {
        private static readonly DownloadProtocol Suwayomi = new("Suwayomi");

        private static DelayProfile GivenStoredProfile()
        {
            var profile = new DelayProfile { Id = 1, UsenetDelay = 10 };
            profile.Items.Add(new DelayProfileProtocolItem { Protocol = Suwayomi, Allowed = true, Delay = 5 });

            return profile;
        }

        [Test]
        public void should_add_omitted_protocols_disabled_on_create()
        {
            var resource = new DelayProfileResource
            {
                Items = [new DelayProfileProtocolItemResource { Protocol = DownloadProtocol.Torrent, Allowed = true }]
            };

            var model = resource.ToModel(null, new[] { DownloadProtocol.Usenet, DownloadProtocol.Torrent, Suwayomi });

            model.Items.Select(i => (i.Protocol, i.Allowed))
                 .Should().Equal((DownloadProtocol.Torrent, true), (DownloadProtocol.Usenet, false), (Suwayomi, false));
        }

        [Test]
        public void should_use_items_when_only_items_changed()
        {
            var stored = GivenStoredProfile();
            var resource = stored.ToResource();
            resource.Items.Single(i => i.Protocol == Suwayomi).Allowed = false;
            resource.Items.Reverse();

            var model = resource.ToModel(stored);

            model.IsAllowedProtocol(Suwayomi).Should().BeFalse();
            model.PreferredProtocol.Should().Be(Suwayomi);
        }

        [Test]
        public void should_use_changed_items()
        {
            var stored = GivenStoredProfile();
            var resource = stored.ToResource();
            resource.Items.Single(i => i.Protocol == DownloadProtocol.Torrent).Delay = 45;

            var model = resource.ToModel(stored);

            model.Items.Select(i => (i.Protocol, i.Allowed, i.Delay))
                 .Should().Equal((DownloadProtocol.Usenet, true, 10), (DownloadProtocol.Torrent, true, 45), (Suwayomi, true, 5));
        }

        [Test]
        public void should_keep_existing_items_when_items_are_omitted()
        {
            var stored = GivenStoredProfile();
            var resource = new DelayProfileResource { Id = 1 };

            var model = resource.ToModel(stored);

            model.Items.Select(i => (i.Protocol, i.Allowed, i.Delay))
                 .Should().Equal((DownloadProtocol.Usenet, true, 10), (DownloadProtocol.Torrent, true, 0), (Suwayomi, true, 5));
        }

        [Test]
        public void should_not_allow_protocols_when_items_are_omitted_on_create()
        {
            var resource = new DelayProfileResource();

            var model = resource.ToModel();

            model.Items.Should().NotContain(i => i.Allowed);
        }

        [Test]
        public void should_map_protocol_name_on_items()
        {
            var resource = GivenStoredProfile().ToResource();

            resource.Items.Select(i => i.Name).Should().Equal("Usenet", "Torrent", "Suwayomi");
        }
    }
}
