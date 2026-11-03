using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.IndexerTests.Protocols
{
    public class SuwayomiTestProtocol : IDownloadProtocol
    {
        public static readonly DownloadProtocol Suwayomi = new("Suwayomi");

        public DownloadProtocol Protocol => Suwayomi;
    }

    [TestFixture]
    public class DownloadProtocolServiceFixture : CoreTest<DownloadProtocolService>
    {
        private class DuplicateProtocol : IDownloadProtocol
        {
            public DownloadProtocol Protocol => new("USENET");
        }

        private class UnknownProtocol : IDownloadProtocol
        {
            public DownloadProtocol Protocol => DownloadProtocol.Unknown;
        }

        private class WebTestProtocol : IDownloadProtocol
        {
            public static readonly DownloadProtocol WebSite = new("WebSite");

            public DownloadProtocol Protocol => WebSite;

            public DownloadProtocolKind Kind => DownloadProtocolKind.Web;
        }

        private void GivenProtocols(params IDownloadProtocol[] protocols)
        {
            Mocker.SetConstant<IEnumerable<IDownloadProtocol>>(protocols);
        }

        [Test]
        public void should_list_built_in_protocols_first()
        {
            GivenProtocols(new SuwayomiTestProtocol(), new TorrentDownloadProtocol(), new UsenetDownloadProtocol());

            Subject.All().Should().Equal(DownloadProtocol.Usenet, DownloadProtocol.Torrent, SuwayomiTestProtocol.Suwayomi);
        }

        [Test]
        public void should_ignore_duplicate_and_reserved_protocols()
        {
            GivenProtocols(new UsenetDownloadProtocol(), new TorrentDownloadProtocol(), new DuplicateProtocol(), new UnknownProtocol());

            Subject.All().Should().Equal(DownloadProtocol.Usenet, DownloadProtocol.Torrent);
            ExceptionVerification.ExpectedErrors(2);
        }

        [Test]
        public void should_report_declared_kinds_and_other_by_default()
        {
            GivenProtocols(new UsenetDownloadProtocol(), new TorrentDownloadProtocol(), new SuwayomiTestProtocol(), new WebTestProtocol());

            Subject.GetKind(DownloadProtocol.Usenet).Should().Be(DownloadProtocolKind.Usenet);
            Subject.GetKind(DownloadProtocol.Torrent).Should().Be(DownloadProtocolKind.Torrent);
            Subject.GetKind(WebTestProtocol.WebSite).Should().Be(DownloadProtocolKind.Web);
            Subject.GetKind(SuwayomiTestProtocol.Suwayomi).Should().Be(DownloadProtocolKind.Other);
            Subject.GetKind(new DownloadProtocol("Missing")).Should().Be(DownloadProtocolKind.Other);
        }
    }
}
