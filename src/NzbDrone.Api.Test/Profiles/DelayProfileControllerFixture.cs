using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Profiles.Delay;

namespace NzbDrone.Api.Test.Profiles
{
    [TestFixture]
    public class DelayProfileControllerFixture : TestBase<DelayProfileController>
    {
        private static readonly DownloadProtocol Suwayomi = new("Suwayomi");

        [Test]
        public void should_return_schema_with_all_registered_protocols_allowed()
        {
            Mocker.GetMock<IDownloadProtocolService>()
                  .Setup(s => s.All())
                  .Returns(new[] { DownloadProtocol.Usenet, DownloadProtocol.Torrent, Suwayomi });

            var schema = Subject.GetTemplates().Value;

            schema.Tags.Should().BeEmpty();
            schema.Items.Select(i => (i.Protocol, i.Name, i.Allowed, i.Delay))
                  .Should().Equal((DownloadProtocol.Usenet, "Usenet", true, 0), (DownloadProtocol.Torrent, "Torrent", true, 0), (Suwayomi, "Suwayomi", true, 0));
        }
    }
}
