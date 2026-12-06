using System.Text;
using FluentAssertions;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Notifications.Stump;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.NotificationTests.Stump
{
    [TestFixture]
    public class StumpProxyFixture : CoreTest<StumpProxy>
    {
        private StumpSettings _settings;
        private HttpRequest _request;

        [SetUp]
        public void Setup()
        {
            _settings = new StumpSettings
            {
                Host = "localhost",
                ApiKey = "test-api-key"
            };

            GivenResponse("{\"data\":{}}");
        }

        private void GivenResponse(string json)
        {
            GivenResponse<StumpLibrariesResource>(json);
            GivenResponse<StumpSeriesListResource>(json);
            GivenResponse<object>(json);
        }

        private void GivenResponse<T>(string json)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Post<StumpResponse<T>>(It.IsAny<HttpRequest>()))
                  .Callback<HttpRequest>(r => _request = r)
                  .Returns<HttpRequest>(r => new HttpResponse<StumpResponse<T>>(new HttpResponse(r, new HttpHeader(), json)));
        }

        private JObject Body => JObject.Parse(Encoding.UTF8.GetString(_request.ContentData));

        [Test]
        public void should_get_libraries_with_api_key()
        {
            GivenResponse("{\"data\":{\"libraries\":{\"nodes\":[{\"id\":\"lib1\",\"name\":\"Manga\",\"path\":\"/data/Manga\",\"config\":{\"libraryPattern\":\"SERIES_BASED\"}}]}}}");

            var libraries = Subject.GetLibraries(_settings);

            _request.Url.ToString().Should().Be("http://localhost:10801/api/graphql");
            _request.Headers.GetValues("Authorization").Should().Contain("Bearer test-api-key");
            _request.Headers.ContentType.Should().Be("application/json");
            libraries.Should().ContainSingle();
            libraries[0].Id.Should().Be("lib1");
            libraries[0].Path.Should().Be("/data/Manga");
            libraries[0].Config.LibraryPattern.Should().Be("SERIES_BASED");
        }

        [Test]
        public void should_find_series_by_path()
        {
            GivenResponse("{\"data\":{\"series\":{\"nodes\":[{\"id\":\"series1\"}]}}}");

            Subject.FindSeriesId(_settings, "/data/Manga/Series Title").Should().Be("series1");

            Body["variables"]["path"].Value<string>().Should().Be("/data/Manga/Series Title");
            Body["query"].Value<string>().Should().Contain("path: { eq: $path }");
        }

        [Test]
        public void should_return_null_when_series_is_not_found()
        {
            GivenResponse("{\"data\":{\"series\":{\"nodes\":[]}}}");

            Subject.FindSeriesId(_settings, "/data/Manga/New").Should().BeNull();
        }

        [Test]
        public void should_scan_series()
        {
            GivenResponse("{\"data\":{\"scanSeries\":true}}");

            Subject.ScanSeries(_settings, "series1");

            Body["query"].Value<string>().Should().Contain("scanSeries(id: $id)");
            Body["variables"]["id"].Value<string>().Should().Be("series1");
        }

        [Test]
        public void should_scan_library()
        {
            GivenResponse("{\"data\":{\"scanLibrary\":true}}");

            Subject.ScanLibrary(_settings, "lib1");

            Body["query"].Value<string>().Should().Contain("scanLibrary(id: $id)");
            Body["variables"]["id"].Value<string>().Should().Be("lib1");
        }

        [Test]
        public void should_scan_all_libraries()
        {
            GivenResponse("{\"data\":{\"scanAllLibraries\":true}}");

            Subject.ScanAllLibraries(_settings);

            Body["query"].Value<string>().Should().Contain("scanAllLibraries");
        }

        [Test]
        public void should_throw_on_graphql_errors()
        {
            GivenResponse("{\"data\":null,\"errors\":[{\"message\":\"Series not found\"}]}");

            Assert.Throws<StumpException>(() => Subject.ScanSeries(_settings, "missing"))
                  .Message.Should().Contain("Series not found");
        }

        [Test]
        public void should_use_ssl_and_url_base()
        {
            _settings.UseSsl = true;
            _settings.UrlBase = "/stump";

            Subject.ScanAllLibraries(_settings);

            _request.Url.ToString().Should().Be("https://localhost:10801/stump/api/graphql");
        }
    }
}
