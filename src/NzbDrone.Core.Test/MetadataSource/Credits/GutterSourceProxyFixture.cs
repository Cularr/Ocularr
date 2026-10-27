using System.Collections.Generic;
using System.Net;
using System.Text.Json.Serialization.Metadata;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.MetadataSource.Credits;
using NzbDrone.Core.MetadataSource.Gutter;
using NzbDrone.Core.MetadataSource.Gutter.Resource;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.Credits
{
    [TestFixture]
    public class GutterSourceProxyFixture : CoreTest<GutterSourceProxy>
    {
        private const string Sources = @"[{""code"":""mangadex"",""title"":""MangaDex"",""text"":""Uses data from [MangaDex](https://mangadex.org)."",""icon"":""/v1/sources/mangadex/icon""},{""code"":""opentome"",""title"":""OpenTome"",""text"":""Data from OpenTome."",""icon"":null,""extra"":1}]";

        private List<string> _requested;

        [SetUp]
        public void Setup()
        {
            _requested = new List<string>();

            Mocker.GetMock<IGutterRequestBuilder>()
                  .Setup(s => s.GutterApi)
                  .Returns(new HttpRequestBuilder("http://gutter.test/base/v1/{route}").CreateFactory());

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<List<SourceResource>>>()))
                  .Returns<HttpRequest, JsonTypeInfo<List<SourceResource>>>((r, t) => new HttpResponseAot<List<SourceResource>>(new HttpResponse(r, new HttpHeader(), Sources), t));
        }

        private void GivenIcon(string contentType, int size = 100, HttpStatusCode status = HttpStatusCode.OK)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r =>
                  {
                      _requested.Add(r.Url.FullUri);
                      var headers = new HttpHeader { ContentType = contentType };
                      return new HttpResponse(r, headers, new byte[size], status);
                  });
        }

        [Test]
        public void should_read_sources()
        {
            var sources = Subject.GetSources();

            sources.Should().HaveCount(2);
            sources[0].Should().Be(new SourceResource("mangadex", "MangaDex", "Uses data from [MangaDex](https://mangadex.org).", "/v1/sources/mangadex/icon"));
            sources[1].Icon.Should().BeNull();
        }

        [TestCase("image/svg+xml", ".svg")]
        [TestCase("image/png", ".png")]
        [TestCase("image/jpeg", ".jpg")]
        [TestCase("image/webp", ".webp")]
        [TestCase("image/svg+xml; charset=utf-8", ".svg")]
        public void should_fetch_icon_below_gutter_base(string contentType, string extension)
        {
            GivenIcon(contentType);

            var icon = Subject.GetIcon("/v1/sources/mangadex/icon");

            icon.Extension.Should().Be(extension);
            icon.Data.Should().HaveCount(100);
            _requested.Should().Equal("http://gutter.test/base/v1/sources/mangadex/icon");
        }

        [TestCase("https://evil.test/v1/sources/mangadex/icon")]
        [TestCase("//evil.test/v1/sources/mangadex/icon")]
        [TestCase("/v1/sources/../../admin/icon")]
        [TestCase("/v1/series/mangadex")]
        [TestCase("")]
        [TestCase(null)]
        public void should_not_fetch_other_paths(string path)
        {
            GivenIcon("image/svg+xml");

            Subject.GetIcon(path).Should().BeNull();

            _requested.Should().BeEmpty();
        }

        [TestCase("text/html")]
        [TestCase("image/gif")]
        [TestCase(null)]
        public void should_drop_unsupported_icon_type(string contentType)
        {
            GivenIcon(contentType);

            Subject.GetIcon("/v1/sources/mangadex/icon").Should().BeNull();
        }

        [Test]
        public void should_drop_empty_icon()
        {
            GivenIcon("image/png", 0);

            Subject.GetIcon("/v1/sources/mangadex/icon").Should().BeNull();
        }

        [Test]
        public void should_drop_oversized_icon()
        {
            GivenIcon("image/png", (256 * 1024) + 1);

            Subject.GetIcon("/v1/sources/mangadex/icon").Should().BeNull();
        }

        [Test]
        public void should_drop_failed_icon()
        {
            GivenIcon("image/png", 10, HttpStatusCode.NotFound);

            Subject.GetIcon("/v1/sources/mangadex/icon").Should().BeNull();
        }
    }
}
