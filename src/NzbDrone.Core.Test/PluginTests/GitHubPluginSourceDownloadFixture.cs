using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.PluginTests
{
    [TestFixture]
    public class GitHubPluginSourceDownloadFixture : GitHubPluginSourceFixtureBase
    {
        [SetUp]
        public void GivenDisk()
        {
            Mocker.GivenRealDisk();
        }

        [Test]
        public void should_reject_download_redirected_to_plain_http()
        {
            var headers = new HttpHeader();
            headers["Location"] = "http://example.com/plugin.zip";
            GivenResponse(headers, HttpStatusCode.Found);

            var file = Path.Combine(TempFolder, "plugin.package");

            Assert.Throws<InvalidOperationException>(() => Subject.DownloadPackage(new RemotePlugin { PackageUrl = "https://example.com/plugin.zip" }, file));

            Mocker.GetMock<IHttpClient>().Verify(c => c.Execute(It.IsAny<HttpRequest>()), Times.Once());
        }

        [Test]
        public void should_reject_package_not_matching_digest()
        {
            GivenResponse(new HttpHeader(), HttpStatusCode.OK);

            var file = Path.Combine(TempFolder, "plugin.package");

            Assert.Throws<InvalidDataException>(() => Subject.DownloadPackage(new RemotePlugin { PackageUrl = "https://example.com/plugin.zip", Sha256 = "00" }, file));
        }

        [Test]
        public void should_accept_package_matching_digest()
        {
            GivenResponse(new HttpHeader(), HttpStatusCode.OK);

            var file = Path.Combine(TempFolder, "plugin.package");
            var emptySha256 = SHA256.HashData(Array.Empty<byte>()).ToHexString();

            Subject.DownloadPackage(new RemotePlugin { PackageUrl = "https://example.com/plugin.zip", Sha256 = emptySha256.ToLowerInvariant() }, file);
        }

        [Test]
        public void should_reject_https_download_redirected_to_local_http()
        {
            var headers = new HttpHeader();
            headers["Location"] = "http://localhost/plugin.zip";
            GivenResponse(headers, HttpStatusCode.Found);

            var file = Path.Combine(TempFolder, "plugin.package");

            Assert.Throws<InvalidOperationException>(() => Subject.DownloadPackage(new RemotePlugin { PackageUrl = "https://example.com/plugin.zip" }, file));
        }
    }
}
