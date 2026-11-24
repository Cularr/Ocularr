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
        [TestCase(" MAL:23390 ", "http://gutter.test/v1/series/mal/23390")]
        [TestCase("mu:mpt5n3o", "http://gutter.test/v1/series/mu/mpt5n3o")]
        [TestCase("md:a1c7c817-4e59-43b7-9365-09675a149a6f", "http://gutter.test/v1/series/md/a1c7c817-4e59-43b7-9365-09675a149a6f")]
        [TestCase("cv:4050-42721", "http://gutter.test/v1/series/cv/4050-42721")]
        [TestCase("ComicVine:42721", "http://gutter.test/v1/series/comicvine/42721")]
        [TestCase("metron:8477", "http://gutter.test/v1/series/metron/8477")]
        [TestCase("gcd:1", "http://gutter.test/v1/series/gcd/1")]
        [TestCase("opentome:abc-1", "http://gutter.test/v1/series/opentome/abc-1")]
        [TestCase("mediaarts:C12345", "http://gutter.test/v1/series/mediaarts/C12345")]
        public void should_look_up_tracker_id(string term, string url)
        {
            Subject.SearchForNewSeries(term, Language.English);

            _requested[0].Should().Be(url);
        }

        [TestCase("isbn:978-1-302-92899-5", "http://gutter.test/v1/series/work/isbn/9781302928995")]
        [TestCase("ISBN:1937867528", "http://gutter.test/v1/series/work/isbn/9781937867522")]
        public void should_look_up_isbn_as_isbn13(string term, string url)
        {
            Subject.SearchForNewSeries(term, Language.English);

            _requested.Should().ContainSingle(r => r.Contains("/isbn/")).Which.Should().Be(url);
        }

        [Test]
        public void should_not_send_invalid_isbn()
        {
            Subject.SearchForNewSeries("isbn:9781302928990", Language.English);

            _requested.Should().NotContain(r => r.Contains("/isbn/"));
        }

        [Test]
        public void should_look_up_isbn_by_work_id()
        {
            Subject.SearchForNewSeriesByWorkId("isbn", "9781302928995", Language.English).Should().BeEmpty();

            _requested.Should().Equal("http://gutter.test/v1/series/work/isbn/9781302928995");
        }

        [Test]
        public void should_look_up_issue_link_by_work_link()
        {
            Subject.SearchForNewSeriesByWorkLink(new System.Uri("https://comicvine.gamespot.com/the-simpsons-1/4000-38957/"), Language.English).Should().BeEmpty();

            _requested.Should().Equal("http://gutter.test/v1/series/work/uri/https%3A%2F%2Fcomicvine.gamespot.com%2Fthe-simpsons-1%2F4000-38957%2F");
        }

        [TestCase(HttpStatusCode.NotFound)]
        [TestCase(HttpStatusCode.BadRequest)]
        public void should_fall_back_to_name_search_when_id_is_not_found(HttpStatusCode statusCode)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SeriesResource>>()))
                  .Returns<HttpRequest, JsonTypeInfo<SeriesResource>>((r, t) =>
                  {
                      _requested.Add(r.Url.FullUri);
                      return new HttpResponseAot<SeriesResource>(new HttpResponse(r, new HttpHeader(), "{}", statusCode), t);
                  });

            Subject.SearchForNewSeries("Re:Zero", Language.English);

            _requested.Should().HaveCount(2);
            _requested[0].Should().Be("http://gutter.test/v1/series/re/Zero");
            System.Web.HttpUtility.ParseQueryString(new System.Uri(_requested[1]).Query)["q"].Should().Be("re:zero");

            ExceptionVerification.IgnoreWarns();
        }

        [TestCase("tag:Fantasy")]
        [TestCase("Author:Someone")]
        [TestCase("creator:Someone")]
        [TestCase("PUBLISHER:Someone")]
        public void should_not_look_up_single_marker(string term)
        {
            Subject.SearchForNewSeries(term, Language.English).Should().BeEmpty();

            _requested.Should().BeEmpty();
        }

        [Test]
        public void should_not_look_up_id_followed_by_another_line()
        {
            Subject.SearchForNewSeries("gcd:1\nextra", Language.English);

            _requested.Should().ContainSingle().Which.Should().StartWith("http://gutter.test/v1/search?");
            System.Web.HttpUtility.ParseQueryString(new System.Uri(_requested[0]).Query)["q"].Should().Be("gcd:1 extra");
        }

        [Test]
        public void should_escape_id_and_keep_original_term_for_fallback()
        {
            Subject.SearchForNewSeries("opentome:a/b?c#d%2F", Language.English);

            _requested.Should().HaveCount(2);
            _requested[0].Should().EndWith("/series/opentome/a%2Fb%3Fc%23d%252F");
            System.Web.HttpUtility.ParseQueryString(new System.Uri(_requested[1]).Query)["q"].Should().Be("opentome:a/b?c#d%2f");
        }

        [Test]
        public void should_not_search_by_name_when_id_is_found()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SeriesResource>>()))
                  .Returns<HttpRequest, JsonTypeInfo<SeriesResource>>((r, t) =>
                  {
                      _requested.Add(r.Url.FullUri);
                      return new HttpResponseAot<SeriesResource>(new HttpResponse(r, new HttpHeader(), @"{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Frieren"", ""type"": ""Manga"" }", HttpStatusCode.OK), t);
                  });

            Subject.SearchForNewSeries("gcd:1", Language.English).Should().ContainSingle();

            _requested.Should().Equal("http://gutter.test/v1/series/gcd/1");
        }

        [Test]
        public void should_look_up_link()
        {
            Subject.SearchForNewSeries(" https://anilist.co/manga/30013 ", Language.English);

            _requested.Should().Equal("http://gutter.test/v1/series/uri/https%3A%2F%2Fanilist.co%2Fmanga%2F30013");
        }

        [Test]
        public void should_look_up_pasted_issue_link_by_work_link()
        {
            Subject.SearchForNewSeries("https://comicvine.gamespot.com/the-simpsons-1/4000-38957/", Language.English);

            _requested.Should().Equal("http://gutter.test/v1/series/work/uri/https%3A%2F%2Fcomicvine.gamespot.com%2Fthe-simpsons-1%2F4000-38957%2F");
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

        [Test]
        public void should_report_invalid_response_of_work_id_lookup()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SeriesResource>>()))
                  .Returns<HttpRequest, JsonTypeInfo<SeriesResource>>((r, t) => new HttpResponseAot<SeriesResource>(new HttpResponse(r, new HttpHeader(), "{", HttpStatusCode.OK), t));

            Assert.Throws<GutterException>(() => Subject.SearchForNewSeriesByWorkId("isbn", "9781302928995", Language.English));

            ExceptionVerification.ExpectedWarns(1);
        }

        [TestCase("mu: the story")]
        [TestCase("MAL: 23390")]
        [TestCase("ComicVine: 42721")]
        [TestCase("gcd:1 extra")]
        [TestCase("tag:Fantasy frieren")]
        [TestCase("al:")]
        public void should_search_by_name(string term)
        {
            Subject.SearchForNewSeries(term, Language.English);

            _requested.Should().ContainSingle().Which.Should().StartWith("http://gutter.test/v1/search?q=");
        }
    }
}
