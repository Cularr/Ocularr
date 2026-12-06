using System.Text;
using FluentAssertions;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Notifications.Kavita;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.NotificationTests.Kavita
{
    [TestFixture]
    public class KavitaProxyFixture : CoreTest<KavitaProxy>
    {
        private KavitaSettings _settings;
        private HttpRequest _request;

        [SetUp]
        public void Setup()
        {
            _settings = new KavitaSettings
            {
                Host = "localhost",
                ApiKey = "test-api-key"
            };

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Post(It.IsAny<HttpRequest>()))
                  .Callback<HttpRequest>(r => _request = r)
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), ""));
        }

        [Test]
        public void should_scan_folder_with_api_key_in_body()
        {
            Subject.ScanFolder(_settings, "/manga/Series Title");

            _request.Url.ToString().Should().Be("http://localhost:5000/api/Library/scan-folder");
            _request.Headers.ContentType.Should().Be("application/json");

            var body = JObject.Parse(Encoding.UTF8.GetString(_request.ContentData));
            body["apiKey"].Value<string>().Should().Be("test-api-key");
            body["folderPath"].Value<string>().Should().Be("/manga/Series Title");
            body["abortOnNoSeriesMatch"].Value<bool>().Should().BeFalse();
        }

        [Test]
        public void should_scan_all_libraries_with_bearer_token()
        {
            Subject.ScanAllLibraries(_settings, "jwt");

            _request.Url.ToString().Should().Be("http://localhost:5000/api/Library/scan-all");
            _request.Headers.GetValues("Authorization").Should().Contain("Bearer jwt");
        }

        [Test]
        public void should_authenticate_with_plugin_api_key()
        {
            HttpRequest request = null;

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Post<KavitaUserResource>(It.IsAny<HttpRequest>()))
                  .Callback<HttpRequest>(r => request = r)
                  .Returns<HttpRequest>(r => new HttpResponse<KavitaUserResource>(new HttpResponse(r, new HttpHeader(), "{\"token\":\"jwt\"}")));

            Subject.Authenticate(_settings).Token.Should().Be("jwt");

            request.Url.ToString().Should().StartWith("http://localhost:5000/api/Plugin/authenticate?apiKey=test-api-key&pluginName=");
        }

        [Test]
        public void should_use_ssl_and_url_base()
        {
            _settings.UseSsl = true;
            _settings.UrlBase = "/kavita";

            Subject.ScanFolder(_settings, "/manga");

            _request.Url.ToString().Should().Be("https://localhost:5000/kavita/api/Library/scan-folder");
        }
    }
}
