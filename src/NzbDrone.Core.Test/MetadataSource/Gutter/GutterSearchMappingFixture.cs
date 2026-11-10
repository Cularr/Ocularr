using System.Linq;
using System.Net;
using System.Text.Json.Serialization.Metadata;
using System.Web;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource.Gutter;
using NzbDrone.Core.MetadataSource.Gutter.Resource;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.Gutter
{
    [TestFixture]
    public class GutterSearchMappingFixture : CoreTest<GutterProxy>
    {
        private const string Manga = @"{
            ""seriesId"": ""00000000-0000-0000-0000-000000000001"",
            ""title"": ""Frieren: Beyond Journey's End"",
            ""overview"": ""The adventure is over."",
            ""type"": ""Manga"",
            ""originalLanguage"": ""ja"",
            ""alternativeTitles"": [
                { ""title"": ""Frieren - Nach dem Ende der Reise"", ""titleType"": 3, ""language"": ""de"", ""isLocalisation"": true },
                { ""title"": ""Frieren"", ""titleType"": 3, ""language"": ""de"", ""overview"": ""Das Abenteuer ist vorbei."" },
                { ""title"": ""葬送のフリーレン"", ""titleType"": 1, ""language"": ""ja"", ""overview"": "" "" }
            ],
            ""creators"": [
                { ""name"": ""Kanehito Yamada"", ""roles"": [""story""] },
                { ""name"": ""Tsukasa Abe"", ""roles"": [""art""] }
            ],
            ""publishers"": [
                { ""name"": ""Shogakukan"", ""type"": ""Original"" },
                { ""name"": ""VIZ Media"", ""type"": ""English"" },
                { ""name"": ""Egmont"", ""type"": ""Other"" }
            ],
            ""externalLinks"": [
                { ""name"": ""MangaBaka"", ""externalId"": ""1"", ""url"": ""https://mangabaka.org/1"", ""relationshipType"": 1 },
                { ""name"": ""AniList"", ""externalId"": ""2"", ""url"": ""https://anilist.co/manga/2"", ""relationshipType"": 1 }
            ]
        }";

        private const string Novel = @"{
            ""seriesId"": ""00000000-0000-0000-0000-000000000002"",
            ""title"": ""Frieren: Prelude"",
            ""type"": ""Novel""
        }";

        private HttpRequest _lastRequest;

        [SetUp]
        public void Setup()
        {
            _lastRequest = null;

            Mocker.GetMock<IGutterRequestBuilder>()
                  .Setup(s => s.GutterApi)
                  .Returns(new HttpRequestBuilder("http://gutter.test/v1/{route}").CreateFactory());

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SearchResponse>>()))
                  .Returns<HttpRequest, JsonTypeInfo<SearchResponse>>((r, _) =>
                  {
                      _lastRequest = r;
                      return new HttpResponseAot<SearchResponse>(new HttpResponse(r, new HttpHeader(), @"{ ""status"": ""success"", ""results"": { ""records"": [" + Manga + "," + Novel + "] } }", HttpStatusCode.OK), GutterJsonContext.Default.SearchResponse);
                  });
        }

        private string[] QueryValues(string key)
        {
            return HttpUtility.ParseQueryString(_lastRequest.Url.Query).GetValues(key) ?? [];
        }

        [Test]
        public void should_send_filter_markers_as_query_params()
        {
            Subject.SearchForNewSeries(@"frieren tag:Fantasy author:""Kanehito Yamada"" publisher:Shogakukan", Language.English);

            QueryValues("q").Should().Equal("frieren");
            QueryValues("tags").Should().Equal("Fantasy");
            QueryValues("creators").Should().Equal("Kanehito Yamada");
            QueryValues("publishers").Should().Equal("Shogakukan");
        }

        [Test]
        public void should_send_repeated_markers_and_creator_alias()
        {
            Subject.SearchForNewSeries(@"Tag:Fantasy beyond tag:""Slice of Life"" creator:Abe journey", Language.English);

            QueryValues("q").Should().Equal("beyond journey");
            QueryValues("tags").Should().Equal("Fantasy", "Slice of Life");
            QueryValues("creators").Should().Equal("Abe");
        }

        [Test]
        public void should_send_repeated_creators_and_publishers()
        {
            Subject.SearchForNewSeries("frieren author:A creator:B publisher:X publisher:Y", Language.English);

            QueryValues("creators").Should().Equal("A", "B");
            QueryValues("publishers").Should().Equal("X", "Y");
        }

        [TestCase("baka:1 tag:Fantasy")]
        [TestCase("gutter:00000000-0000-0000-0000-000000000002 tag:Fantasy")]
        public void should_keep_prefix_validation_before_markers(string term)
        {
            Subject.SearchForNewSeries(term, Language.English).Should().BeEmpty();

            _lastRequest.Should().BeNull();
        }

        [Test]
        public void should_not_search_when_only_markers_are_given()
        {
            var result = Subject.SearchForNewSeries("tag:Fantasy publisher:Shogakukan", Language.English);

            result.Should().BeEmpty();
            _lastRequest.Should().BeNull();
        }

        [Test]
        public void should_search_plain_text_without_filter_params()
        {
            Subject.SearchForNewSeries("Frieren", Language.English);

            QueryValues("q").Should().Equal("frieren");
            QueryValues("tags").Should().BeEmpty();
            QueryValues("creators").Should().BeEmpty();
            QueryValues("publishers").Should().BeEmpty();
        }

        [Test]
        public void should_not_return_novels()
        {
            var result = Subject.SearchForNewSeries("frieren", Language.English);

            result.Should().ContainSingle().Which.Title.Should().Be("Frieren: Beyond Journey's End");
        }

        [Test]
        public void should_map_links_creators_and_publishers_on_search_results()
        {
            var series = Subject.SearchForNewSeries("frieren", Language.English).Single();

            series.ExternalLinks.Select(l => l.Url).Should().Equal("https://mangabaka.org/1", "https://anilist.co/manga/2");
            series.Creators.Select(c => (c.Name, c.Roles.Single())).Should().Equal(("Kanehito Yamada", CreatorRole.Story), ("Tsukasa Abe", CreatorRole.Art));
            series.OriginalPublisher.Should().Be("Shogakukan");
            series.EnglishPublisher.Should().Be("VIZ Media");
        }

        [Test]
        public void should_use_overview_from_another_title_of_the_same_language()
        {
            var series = Subject.SearchForNewSeries("frieren", Language.German).Single();

            series.Title.Should().Be("Frieren - Nach dem Ende der Reise");
            series.Overview.Should().Be("Das Abenteuer ist vorbei.");
        }

        [Test]
        public void should_fall_back_to_main_overview_without_localised_overview()
        {
            var series = Subject.SearchForNewSeries("frieren", Language.Japanese).Single();

            series.Overview.Should().Be("The adventure is over.");
        }

        [TestCase(@"frieren author:""""")]
        [TestCase(@"frieren author:""   """)]
        public void should_ignore_empty_marker_values(string term)
        {
            Subject.SearchForNewSeries(term, Language.English);

            QueryValues("q").Should().Equal("frieren");
            QueryValues("creators").Should().BeEmpty();
        }

        [Test]
        public void should_keep_unfinished_quoted_marker_as_text()
        {
            Subject.SearchForNewSeries(@"frieren author:""Kanehito Yamada", Language.English);

            QueryValues("q").Should().Equal(@"frieren author:""kanehito yamada");
            QueryValues("creators").Should().BeEmpty();
        }

        [Test]
        public void should_not_extract_markers_inside_unfinished_quote()
        {
            Subject.SearchForNewSeries(@"frieren tag:Drama author:""Kanehito tag:Fantasy", Language.English);

            QueryValues("q").Should().Equal(@"frieren author:""kanehito tag:fantasy");
            QueryValues("tags").Should().Equal("Drama");
            QueryValues("creators").Should().BeEmpty();
        }

        [Test]
        public void should_consume_quoted_value_containing_marker_text()
        {
            Subject.SearchForNewSeries(@"frieren author:""Someone tag:"" tag:Fantasy", Language.English);

            QueryValues("q").Should().Equal("frieren");
            QueryValues("creators").Should().Equal("Someone tag:");
            QueryValues("tags").Should().Equal("Fantasy");
        }

        [Test]
        public void should_fall_back_to_main_overview_for_translation_without_overview()
        {
            var series = Subject.SearchForNewSeries("frieren", Language.English).Single();

            series.Translations.Should().ContainSingle(t => t.Language == Language.Japanese).Which.Overview.Should().Be("The adventure is over.");
        }

        private void GivenNovelSeriesResponse()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SeriesResource>>()))
                  .Returns<HttpRequest, JsonTypeInfo<SeriesResource>>((r, _) => new HttpResponseAot<SeriesResource>(new HttpResponse(r, new HttpHeader(), Novel, HttpStatusCode.OK), GutterJsonContext.Default.SeriesResource));
        }

        [TestCase("baka:1")]
        [TestCase("gutter:00000000-0000-0000-0000-000000000002")]
        [TestCase("anilist:1")]
        [TestCase("https://mangabaka.org/1")]
        public void should_not_return_novels_found_by_prefix(string term)
        {
            GivenNovelSeriesResponse();

            Subject.SearchForNewSeries(term, Language.English).Should().BeEmpty();
        }

        [Test]
        public void should_not_return_novel_already_in_library()
        {
            Mocker.GetMock<NzbDrone.Core.Comic.ISeriesService>()
                  .Setup(s => s.FindByForeignSeriesId(new System.Guid("00000000-0000-0000-0000-000000000002")))
                  .Returns(new Series { Title = "Frieren: Prelude", SeriesType = SeriesType.Novel });

            Subject.SearchForNewSeries("gutter:00000000-0000-0000-0000-000000000002", Language.English).Should().BeEmpty();
        }

        [Test]
        public void should_not_return_novels_found_by_external_id()
        {
            GivenNovelSeriesResponse();

            Subject.SearchForNewSeriesByExternalId("mangabaka", "1", Language.English).Should().BeEmpty();
            Subject.SearchForNewSeriesByExternalLink(new System.Uri("https://mangabaka.org/1"), Language.English).Should().BeEmpty();
        }
    }
}
