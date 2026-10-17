using System;
using System.Net;
using System.Text.Json.Serialization.Metadata;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource.Gutter;
using NzbDrone.Core.MetadataSource.Gutter.Resource;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.Gutter
{
    [TestFixture]
    public class GutterTranslationFixture : CoreTest<GutterProxy>
    {
        private const string SeriesJson = @"{
            ""seriesId"": ""00000000-0000-0000-0000-000000001677"",
            ""title"": ""Chainsaw Man"",
            ""overview"": ""Denji is a young man trapped in poverty."",
            ""originalLanguage"": ""ja"",
            ""translations"": [
                { ""language"": ""ja"", ""title"": ""チェンソーマン"", ""overview"": null },
                { ""language"": ""de"", ""title"": ""Chainsaw Man (DE)"", ""overview"": ""Denji ist ein junger Mann."" },
                { ""language"": ""pt-br"", ""title"": ""Homem Motosserra"", ""overview"": null },
                { ""language"": ""xx"", ""title"": ""Unknown"", ""overview"": null },
                { ""language"": ""fr"", ""title"": """", ""overview"": null }
            ]
        }";

        private HttpRequest _lastRequest;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IGutterRequestBuilder>()
                  .Setup(s => s.GutterApi)
                  .Returns(new HttpRequestBuilder("http://gutter.test/v1/{route}").CreateFactory());
        }

        private void GivenSeriesResponse(string json)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SeriesResource>>()))
                  .Returns<HttpRequest, JsonTypeInfo<SeriesResource>>((r, _) =>
                  {
                      _lastRequest = r;
                      return new HttpResponseAot<SeriesResource>(new HttpResponse(r, new HttpHeader(), json, HttpStatusCode.OK), GutterJsonContext.Default.SeriesResource);
                  });
        }

        private void GivenSearchResponse()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SearchResponse>>()))
                  .Returns<HttpRequest, JsonTypeInfo<SearchResponse>>((r, _) =>
                  {
                      _lastRequest = r;
                      return new HttpResponseAot<SearchResponse>(new HttpResponse(r, new HttpHeader(), @"{ ""status"": ""ok"", ""results"": { ""records"": [] } }", HttpStatusCode.OK), GutterJsonContext.Default.SearchResponse);
                  });
        }

        [TestCase("de")]
        [TestCase("ja")]
        public void should_send_two_letter_language_code(string code)
        {
            GivenSeriesResponse(SeriesJson);

            Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), IsoLanguages.Find(code).Language);

            _lastRequest.Url.Query.Should().Contain($"language={code}");
        }

        [Test]
        public void should_send_region_for_regional_language()
        {
            GivenSeriesResponse(SeriesJson);

            Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.PortugueseBrazil);

            _lastRequest.Url.Query.Should().Contain("language=pt-br");
        }

        [Test]
        public void should_send_plain_code_for_default_regional_language()
        {
            GivenSeriesResponse(SeriesJson);

            Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.Portuguese);

            _lastRequest.Url.Query.Should().Contain("language=pt");
            _lastRequest.Url.Query.Should().NotContain("pt-");
        }

        [Test]
        public void should_fall_back_to_english_without_language()
        {
            GivenSeriesResponse(SeriesJson);

            Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), null);

            _lastRequest.Url.Query.Should().Contain("language=en");
        }

        [Test]
        public void should_send_language_when_searching()
        {
            GivenSearchResponse();

            Subject.SearchForNewSeries("chainsaw man", Language.German);

            _lastRequest.Url.Query.Should().Contain("language=de");
        }

        [Test]
        public void should_send_language_when_searching_by_external_id()
        {
            GivenSeriesResponse(SeriesJson);

            Subject.SearchForNewSeriesByExternalId("anilist", "105778", Language.German);

            _lastRequest.Url.Query.Should().Contain("language=de");
        }

        [Test]
        public void should_map_translations_with_known_languages_and_titles()
        {
            GivenSeriesResponse(SeriesJson);

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.English).Series;

            series.Translations.Should().HaveCount(3);
            series.Translations.Should().Contain(t => t.Language == Language.German && t.Title == "Chainsaw Man (DE)" && t.Overview == "Denji ist ein junger Mann.");
            series.Translations.Should().Contain(t => t.Language == Language.PortugueseBrazil && t.Title == "Homem Motosserra");
            series.Translations.Should().OnlyContain(t => t.CleanTitle.IsNotNullOrWhiteSpace());
        }

        [Test]
        public void should_set_original_title_from_original_language_translation()
        {
            GivenSeriesResponse(SeriesJson);

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.English).Series;

            series.OriginalTitle.Should().Be("チェンソーマン");
            series.CleanOriginalTitle.Should().NotBeNullOrWhiteSpace();
        }

        [Test]
        public void should_handle_gutter_without_translations()
        {
            GivenSeriesResponse(@"{ ""seriesId"": ""00000000-0000-0000-0000-000000001677"", ""title"": ""Chainsaw Man"", ""originalLanguage"": ""ja"" }");

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.German).Series;

            series.Title.Should().Be("Chainsaw Man");
            series.Translations.Should().BeEmpty();
            series.OriginalTitle.Should().BeNull();
            series.CleanOriginalTitle.Should().BeNull();
        }

        [Test]
        public void should_not_report_translations_when_gutter_sends_none()
        {
            GivenSeriesResponse(@"{ ""seriesId"": ""00000000-0000-0000-0000-000000001677"", ""title"": ""Chainsaw Man"", ""originalLanguage"": ""ja"" }");

            Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.German).Translations.Should().BeNull();
        }

        [Test]
        public void should_report_translations_when_gutter_sends_them()
        {
            GivenSeriesResponse(SeriesJson);

            Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.German).Translations.Should().HaveCount(3);
        }

        [Test]
        public void should_skip_translations_without_language_and_keep_first_per_language()
        {
            GivenSeriesResponse(@"{
                ""seriesId"": ""00000000-0000-0000-0000-000000001677"",
                ""title"": ""Chainsaw Man"",
                ""originalLanguage"": ""ja"",
                ""translations"": [
                    { ""language"": null, ""title"": ""No Language"", ""overview"": null },
                    { ""title"": ""Missing Language"", ""overview"": null },
                    { ""language"": ""de"", ""title"": ""Chainsaw Man (DE)"", ""overview"": null },
                    { ""language"": ""de"", ""title"": ""Kettensägenmann"", ""overview"": null }
                ]
            }");

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.English).Series;

            series.Translations.Should().ContainSingle().Which.Title.Should().Be("Chainsaw Man (DE)");
        }

        [Test]
        public void should_take_original_title_from_first_usable_original_language_translation()
        {
            GivenSeriesResponse(@"{
                ""seriesId"": ""00000000-0000-0000-0000-000000001677"",
                ""title"": ""Chainsaw Man"",
                ""originalLanguage"": ""ja"",
                ""translations"": [
                    { ""language"": ""ja"", ""title"": """", ""overview"": null },
                    { ""language"": ""ja"", ""title"": ""チェンソーマン"", ""overview"": null }
                ]
            }");

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.English).Series;

            series.OriginalTitle.Should().Be("チェンソーマン");
            series.CleanOriginalTitle.Should().NotBeNullOrWhiteSpace();
        }

        [Test]
        public void should_set_requested_language_on_series_info()
        {
            GivenSeriesResponse(SeriesJson);

            Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.German).Series.Language.Should().Be(Language.German);
        }

        [Test]
        public void should_set_requested_language_on_lookup_results()
        {
            GivenSeriesResponse(SeriesJson);

            Subject.SearchForNewSeriesByExternalId("anilist", "105778", Language.German)
                   .Should().ContainSingle().Which.Language.Should().Be(Language.German);
        }
    }
}
