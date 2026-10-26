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
        public void should_keep_plugin_items_when_old_ui_changes_legacy_fields()
        {
            var stored = GivenStoredProfile();
            var resource = stored.ToResource();
            resource.Items = [];
            resource.TorrentDelay = 120;
            resource.PreferredProtocol = DownloadProtocol.Torrent;

            var model = resource.ToModel(stored);

            model.Items.Select(i => (i.Protocol, i.Delay)).Should().Equal((DownloadProtocol.Torrent, 120), (DownloadProtocol.Usenet, 10), (Suwayomi, 5));
        }

        [Test]
        public void should_apply_legacy_change_when_ui_echoes_stale_items()
        {
            var stored = GivenStoredProfile();
            var resource = stored.ToResource();
            resource.EnableUsenet = false;

            var model = resource.ToModel(stored);

            model.EnableUsenet.Should().BeFalse();
            model.IsAllowedProtocol(Suwayomi).Should().BeTrue();
        }

        [Test]
        public void should_give_same_result_when_legacy_change_is_retried()
        {
            var stored = GivenStoredProfile();
            var resource = stored.ToResource();
            resource.UsenetDelay = 20;
            resource.PreferredProtocol = DownloadProtocol.Torrent;

            var first = resource.ToModel(stored);
            var retried = resource.ToModel(first);

            retried.Items.Select(i => (i.Protocol, i.Allowed, i.Delay))
                   .Should().Equal(first.Items.Select(i => (i.Protocol, i.Allowed, i.Delay)));
            retried.UsenetDelay.Should().Be(20);
            retried.PreferredProtocol.Should().Be(DownloadProtocol.Torrent);
        }

        [Test]
        public void should_not_allow_protocols_omitted_on_create()
        {
            var resource = new DelayProfileResource { EnableTorrent = true };

            var model = resource.ToModel();

            model.EnableUsenet.Should().BeFalse();
            model.EnableTorrent.Should().BeTrue();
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
        public void should_keep_plugin_protocol_position_when_legacy_preference_round_trips()
        {
            var stored = new DelayProfile { Id = 1 };
            stored.Items.Insert(1, new DelayProfileProtocolItem { Protocol = Suwayomi, Allowed = true });
            var resource = stored.ToResource();
            resource.Items = [];

            resource.PreferredProtocol = DownloadProtocol.Torrent;
            var torrentFirst = resource.ToModel(stored);

            resource.PreferredProtocol = DownloadProtocol.Usenet;
            var usenetFirst = resource.ToModel(torrentFirst);

            torrentFirst.Items.Select(i => i.Protocol).Should().Equal(DownloadProtocol.Torrent, Suwayomi, DownloadProtocol.Usenet);
            usenetFirst.Items.Select(i => i.Protocol).Should().Equal(DownloadProtocol.Usenet, Suwayomi, DownloadProtocol.Torrent);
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
        public void should_not_touch_items_when_legacy_fields_are_omitted()
        {
            var stored = GivenStoredProfile();
            var resource = new DelayProfileResource
            {
                Id = 1,
                Items = stored.ToResource().Items
            };
            resource.Items.Single(i => i.Protocol == DownloadProtocol.Torrent).Delay = 45;

            var model = resource.ToModel(stored);

            model.Items.Select(i => (i.Protocol, i.Allowed, i.Delay))
                 .Should().Equal((DownloadProtocol.Usenet, true, 10), (DownloadProtocol.Torrent, true, 45), (Suwayomi, true, 5));
        }

        [Test]
        public void should_create_from_legacy_fields_only()
        {
            var resource = new DelayProfileResource { EnableUsenet = true, EnableTorrent = false, PreferredProtocol = DownloadProtocol.Usenet, TorrentDelay = 30 };

            var model = resource.ToModel();

            model.EnableTorrent.Should().BeFalse();
            model.TorrentDelay.Should().Be(30);
        }

        [Test]
        public void should_expose_items_and_legacy_fields()
        {
            var resource = GivenStoredProfile().ToResource();

            resource.UsenetDelay.Should().Be(10);
            resource.Items.Should().HaveCount(3);
        }
    }
}
