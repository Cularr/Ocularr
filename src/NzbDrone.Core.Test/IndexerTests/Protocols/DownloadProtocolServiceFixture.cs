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
    }
}
