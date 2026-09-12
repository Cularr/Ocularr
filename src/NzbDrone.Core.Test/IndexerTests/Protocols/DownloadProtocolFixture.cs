using System.ComponentModel;
using System.Linq;
using System.Text.Json;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.IndexerTests.Protocols
{
    [TestFixture]
    public class DownloadProtocolFixture : TestBase
    {
        private class Holder
        {
            public DownloadProtocol Protocol { get; set; }
            public DownloadProtocol? Optional { get; set; }
        }

        [TestCase("0", "Unknown")]
        [TestCase("1", "Usenet")]
        [TestCase("2", "Torrent")]
        [TestCase("usenet", "Usenet")]
        [TestCase("TORRENT", "Torrent")]
        [TestCase(" Suwayomi ", "Suwayomi")]
        public void should_parse_protocol(string value, string name)
        {
            DownloadProtocol.Parse(value).Name.Should().Be(name);
        }

        [Test]
        public void should_sort_builtin_protocols_before_plugin_protocols()
        {
            var protocols = new[] { new DownloadProtocol("Suwayomi"), DownloadProtocol.Torrent, new DownloadProtocol("Bridge"), DownloadProtocol.Usenet, DownloadProtocol.Unknown };

            protocols.OrderBy(p => p).Select(p => p.Name).Should().Equal("Unknown", "Usenet", "Torrent", "Bridge", "Suwayomi");
        }

        [TestCase("")]
        [TestCase("  ")]
        [TestCase("3")]
        [TestCase("-1")]
        public void should_reject_invalid_protocol(string value)
        {
            DownloadProtocol.TryParse(value, out _).Should().BeFalse();
        }

        [TestCase("3d")]
        [TestCase("Manga Bridge")]
        [TestCase("")]
        public void should_not_construct_names_that_cannot_round_trip(string name)
        {
            Assert.Throws<System.ArgumentException>(() => new DownloadProtocol(name));
        }

        [TestCase("Suwayomi")]
        [TestCase("manga-bridge_2.0")]
        public void constructed_names_should_round_trip(string name)
        {
            var protocol = new DownloadProtocol(name);

            JsonSerializer.Deserialize<Holder>(JsonSerializer.Serialize(new Holder { Protocol = protocol })).Protocol.Should().Be(protocol);
            DownloadProtocol.Parse(protocol.Id).Should().Be(protocol);
        }

        [Test]
        public void default_should_be_unknown()
        {
            default(DownloadProtocol).Should().Be(DownloadProtocol.Unknown);
            default(DownloadProtocol).Name.Should().Be("Unknown");
            default(DownloadProtocol).Id.Should().Be("unknown");
        }

        [Test]
        public void should_compare_case_insensitive_with_matching_hash()
        {
            var plugin = new DownloadProtocol("Suwayomi");
            var lower = new DownloadProtocol("suwayomi");

            (plugin == lower).Should().BeTrue();
            plugin.GetHashCode().Should().Be(lower.GetHashCode());
            (plugin == DownloadProtocol.Usenet).Should().BeFalse();
        }

        [Test]
        public void should_round_trip_json_as_lowercase_id()
        {
            var json = JsonSerializer.Serialize(new Holder { Protocol = new DownloadProtocol("Suwayomi"), Optional = DownloadProtocol.Torrent });

            json.Should().Be("{\"Protocol\":\"suwayomi\",\"Optional\":\"torrent\"}");

            var holder = JsonSerializer.Deserialize<Holder>("{\"Protocol\":1,\"Optional\":null}");
            holder.Protocol.Should().Be(DownloadProtocol.Usenet);
            holder.Optional.Should().BeNull();
        }

        [Test]
        public void should_round_trip_newtonsoft()
        {
            var json = Newtonsoft.Json.JsonConvert.SerializeObject(new Holder { Protocol = DownloadProtocol.Usenet });

            json.Should().Contain("\"Protocol\":\"usenet\"");
            Newtonsoft.Json.JsonConvert.DeserializeObject<Holder>("{\"Protocol\":\"2\"}").Protocol.Should().Be(DownloadProtocol.Torrent);
        }

        [Test]
        public void should_convert_from_query_string()
        {
            TypeDescriptor.GetConverter(typeof(DownloadProtocol)).ConvertFromInvariantString("torrent").Should().Be(DownloadProtocol.Torrent);
        }

        [Test]
        public void should_parse_registered_protocol_with_its_name()
        {
            DownloadProtocol.RegisterName(new DownloadProtocol("MangaBridgeTest"));

            DownloadProtocol.Parse("mangabridgetest").Name.Should().Be("MangaBridgeTest");
        }
    }
}
