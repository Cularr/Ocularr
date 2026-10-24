using System.Collections.Generic;
using System.Net;
using System.Text.Json.Serialization.Metadata;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource.Gutter;
using NzbDrone.Core.MetadataSource.Gutter.Resource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MetadataSource.Gutter
{
    [TestFixture]
    public class GutterLookupFixture : CoreTest<GutterProxy>
    {
        private List<string> _requested;

        [SetUp]
        public void Setup()
        {
            _requested = new List<string>();

            Mocker.GetMock<IGutterRequestBuilder>()
                  .Setup(s => s.GutterApi)
                  .Returns(new HttpRequestBuilder("http://gutter.test/v1/{route}").CreateFactory());

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SeriesResource>>()))
                  .Returns<HttpRequest, JsonTypeInfo<SeriesResource>>((r, t) =>
                  {
                      _requested.Add(r.Url.FullUri);
                      return new HttpResponseAot<SeriesResource>(new HttpResponse(r, new HttpHeader(), "{}", HttpStatusCode.NotFound), t);
                  });

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SearchResponse>>()))
                  .Returns<HttpRequest, JsonTypeInfo<SearchResponse>>((r, t) =>
                  {
                      _requested.Add(r.Url.FullUri);
                      return new HttpResponseAot<SearchResponse>(new HttpResponse(r, new HttpHeader(), "{}", HttpStatusCode.OK), t);
                  });
        }

        [TestCase("al:30013", "http://gutter.test/v1/series/al/30013")]
        [TestCase("shikimori:1", "http://gutter.test/v1/series/shikimori/1")]
        [TestCase("MAL: 23390 ", "http://gutter.test/v1/series/mal/23390")]
        [TestCase("mu:mpt5n3o", "http://gutter.test/v1/series/mu/mpt5n3o")]
        [TestCase("md:a1c7c817-4e59-43b7-9365-09675a149a6f", "http://gutter.test/v1/series/md/a1c7c817-4e59-43b7-9365-09675a149a6f")]
        [TestCase("cv:4050-42721", "http://gutter.test/v1/series/cv/4050-42721")]
        [TestCase("ComicVine: 42721", "http://gutter.test/v1/series/comicvine/42721")]
        [TestCase("metron:8477", "http://gutter.test/v1/series/metron/8477")]
        public void should_look_up_tracker_id(string term, string url)
        {
            Subject.SearchForNewSeries(term, Language.English);

            _requested.Should().Equal(url);
        }

        [Test]
        public void should_look_up_link()
        {
            Subject.SearchForNewSeries(" https://anilist.co/manga/30013 ", Language.English);

            _requested.Should().Equal("http://gutter.test/v1/series/uri/https%3A%2F%2Fanilist.co%2Fmanga%2F30013");
        }

        [TestCase("al:30013")]
        [TestCase("https://anilist.co/manga/30013")]
        public void should_report_invalid_lookup_response(string term)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SeriesResource>>()))
                  .Returns<HttpRequest, JsonTypeInfo<SeriesResource>>((r, t) => new HttpResponseAot<SeriesResource>(new HttpResponse(r, new HttpHeader(), "{", HttpStatusCode.OK), t));

            Assert.Throws<GutterException>(() => Subject.SearchForNewSeries(term, Language.English));

            ExceptionVerification.ExpectedWarns(1);
        }

        [TestCase("Re:Zero")]
        [TestCase("mu: the story")]
        [TestCase("al:")]
        public void should_search_by_name(string term)
        {
            Subject.SearchForNewSeries(term, Language.English);

            _requested.Should().ContainSingle().Which.Should().StartWith("http://gutter.test/v1/search?q=");
        }
    }
}
