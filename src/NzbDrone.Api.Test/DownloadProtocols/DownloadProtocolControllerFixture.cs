using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.DownloadProtocols;

namespace NzbDrone.Api.Test.DownloadProtocols
{
    [TestFixture]
    public class DownloadProtocolControllerFixture : TestBase<DownloadProtocolController>
    {
        [Test]
        public void should_list_protocols_with_kind()
        {
            var mangaRead = new DownloadProtocol("MangaRead");

            Mocker.GetMock<IDownloadProtocolService>().Setup(s => s.All()).Returns(new[] { DownloadProtocol.Usenet, mangaRead });
            Mocker.GetMock<IDownloadProtocolService>().Setup(s => s.GetKind(DownloadProtocol.Usenet)).Returns(DownloadProtocolKind.Usenet);
            Mocker.GetMock<IDownloadProtocolService>().Setup(s => s.GetKind(mangaRead)).Returns(DownloadProtocolKind.Web);

            Subject.GetAll().Value.Should().BeEquivalentTo(new[]
            {
                new { Protocol = DownloadProtocol.Usenet, Name = "Usenet", Kind = DownloadProtocolKind.Usenet },
                new { Protocol = mangaRead, Name = "MangaRead", Kind = DownloadProtocolKind.Web }
            });
        }
    }
}
