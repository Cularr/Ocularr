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
            ""alternativeTitles"": [
                { ""title"": ""Chainsaw Man"", ""titleType"": 0, ""language"": ""en"", ""comment"": ""English"", ""isLocalisation"": true },
                { ""title"": ""Chensōman"", ""titleType"": 2, ""language"": ""ja-Latn"", ""comment"": ""Japanese (Romanized)"", ""isLocalisation"": true },
                { ""title"": ""チェンソーマン"", ""titleType"": 1, ""language"": ""ja"", ""comment"": ""Japanese"", ""isLocalisation"": true },
                { ""title"": ""Kettensägenmann"", ""titleType"": 3, ""language"": ""de"", ""comment"": ""Deutsch"", ""isLocalisation"": false },
                { ""title"": ""Chainsaw Man (DE)"", ""titleType"": 3, ""language"": ""de"", ""comment"": ""Deutsch"", ""isLocalisation"": true, ""overview"": ""Denji ist ein junger Mann."" },
                { ""title"": ""Homem Motosserra"", ""titleType"": 3, ""language"": ""pt-br"", ""comment"": ""Português (Brasil)"" },
                { ""title"": ""鏈鋸人"", ""titleType"": 3, ""language"": ""zh-Hant"", ""comment"": ""中文 (繁體)"", ""isLocalisation"": true },
                { ""title"": ""Unknown"", ""titleType"": 3, ""language"": ""xx"", ""comment"": ""Unknown (unknown)"" },
                { ""title"": """", ""titleType"": 3, ""language"": ""fr"", ""comment"": ""Français"" }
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

        private void GivenSearchResponse(string records = "")
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SearchResponse>>()))
                  .Returns<HttpRequest, JsonTypeInfo<SearchResponse>>((r, _) =>
                  {
                      _lastRequest = r;
                      return new HttpResponseAot<SearchResponse>(new HttpResponse(r, new HttpHeader(), @"{ ""status"": ""ok"", ""results"": { ""records"": [" + records + "] } }", HttpStatusCode.OK), GutterJsonContext.Default.SearchResponse);
                  });
        }

        [Test]
        public void should_not_send_language_for_series()
        {
            GivenSeriesResponse(SeriesJson);

            Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.German);

            _lastRequest.Url.Query.Should().NotContain("language");
        }

        [Test]
        public void should_not_send_language_when_searching()
        {
            GivenSearchResponse();

            Subject.SearchForNewSeries("chainsaw man", Language.German);

            _lastRequest.Url.Query.Should().NotContain("language");
        }

        [Test]
        public void should_not_send_language_when_searching_by_external_id()
        {
            GivenSeriesResponse(SeriesJson);

            Subject.SearchForNewSeriesByExternalId("anilist", "105778", Language.German);

            _lastRequest.Url.Query.Should().NotContain("language");
        }

        [Test]
        public void should_map_translations_with_known_languages_and_titles()
        {
            GivenSeriesResponse(SeriesJson);

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.English).Series;

            series.Translations.Should().HaveCount(4);
            series.Translations.Should().Contain(t => t.Language == Language.German && t.Title == "Chainsaw Man (DE)" && t.Overview == "Denji ist ein junger Mann.");
            series.Translations.Should().Contain(t => t.Language == Language.PortugueseBrazil && t.Title == "Homem Motosserra");
            series.Translations.Should().Contain(t => t.Language == Language.Japanese && t.Title == "チェンソーマン");
            series.Translations.Should().Contain(t => t.Language == Language.English && t.Title == "Chainsaw Man");
            series.Translations.Should().OnlyContain(t => t.CleanTitle.IsNotNullOrWhiteSpace());
        }

        [Test]
        public void should_prefer_localisation_over_earlier_title_of_same_language()
        {
            GivenSeriesResponse(SeriesJson);

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.English).Series;

            series.Translations.Should().ContainSingle(t => t.Language == Language.German).Which.Title.Should().Be("Chainsaw Man (DE)");
        }

        [Test]
        public void should_not_use_romanized_or_traditional_chinese_titles_as_translations()
        {
            GivenSeriesResponse(SeriesJson);

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.English).Series;

            series.Translations.Should().NotContain(t => t.Title == "Chensōman" || t.Title == "鏈鋸人");
            series.Translations.Should().NotContain(t => t.Language == Language.Chinese);
        }

        [Test]
        public void should_localise_title_and_overview_for_series_language()
        {
            GivenSeriesResponse(SeriesJson);

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.German).Series;

            series.Title.Should().Be("Chainsaw Man (DE)");
            series.CleanTitle.Should().Be("Chainsaw Man (DE)".CleanSeriesTitle());
            series.Overview.Should().Be("Denji ist ein junger Mann.");
        }

        [Test]
        public void should_fall_back_to_main_overview_when_localisation_has_none()
        {
            GivenSeriesResponse(SeriesJson);

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.PortugueseBrazil).Series;

            series.Title.Should().Be("Homem Motosserra");
            series.Overview.Should().Be("Denji is a young man trapped in poverty.");
        }

        [Test]
        public void should_fall_back_to_main_title_without_localisation()
        {
            GivenSeriesResponse(SeriesJson);

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.Italian).Series;

            series.Title.Should().Be("Chainsaw Man");
            series.Overview.Should().Be("Denji is a young man trapped in poverty.");
        }

        [Test]
        public void should_fall_back_to_main_title_without_language()
        {
            GivenSeriesResponse(SeriesJson);

            Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), null).Series.Title.Should().Be("Chainsaw Man");
        }

        [Test]
        public void should_set_original_title_from_native_title()
        {
            GivenSeriesResponse(SeriesJson);

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.English).Series;

            series.OriginalTitle.Should().Be("チェンソーマン");
            series.CleanOriginalTitle.Should().NotBeNullOrWhiteSpace();
        }

        [Test]
        public void should_prefer_native_title_for_original_language()
        {
            GivenSeriesResponse(@"{
                ""seriesId"": ""00000000-0000-0000-0000-000000001677"",
                ""title"": ""Chainsaw Man"",
                ""originalLanguage"": ""ja"",
                ""alternativeTitles"": [
                    { ""title"": ""チェンソーマン (新装版)"", ""titleType"": 3, ""language"": ""ja"", ""isLocalisation"": true },
                    { ""title"": ""チェンソーマン"", ""titleType"": 1, ""language"": ""ja"" }
                ]
            }");

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.Japanese).Series;

            series.Title.Should().Be("チェンソーマン");
            series.OriginalTitle.Should().Be("チェンソーマン");
        }

        [Test]
        public void should_handle_gutter_without_alternative_titles()
        {
            GivenSeriesResponse(@"{ ""seriesId"": ""00000000-0000-0000-0000-000000001677"", ""title"": ""Chainsaw Man"", ""originalLanguage"": ""ja"" }");

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.German).Series;

            series.Title.Should().Be("Chainsaw Man");
            series.Translations.Should().BeEmpty();
            series.OriginalTitle.Should().BeNull();
            series.CleanOriginalTitle.Should().BeNull();
        }

        [Test]
        public void should_not_report_translations_when_gutter_sends_no_alternative_titles()
        {
            GivenSeriesResponse(@"{ ""seriesId"": ""00000000-0000-0000-0000-000000001677"", ""title"": ""Chainsaw Man"", ""originalLanguage"": ""ja"" }");

            Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.German).Translations.Should().BeNull();
        }

        [Test]
        public void should_report_translations_when_gutter_sends_alternative_titles()
        {
            GivenSeriesResponse(SeriesJson);

            Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.German).Translations.Should().HaveCount(4);
        }

        [Test]
        public void should_skip_titles_without_language_and_keep_first_per_language()
        {
            GivenSeriesResponse(@"{
                ""seriesId"": ""00000000-0000-0000-0000-000000001677"",
                ""title"": ""Chainsaw Man"",
                ""originalLanguage"": ""ja"",
                ""alternativeTitles"": [
                    { ""title"": ""No Language"", ""titleType"": 3 },
                    { ""title"": ""Chainsaw Man (DE)"", ""titleType"": 3, ""language"": ""de"" },
                    { ""title"": ""Kettensägenmann"", ""titleType"": 3, ""language"": ""de"" }
                ]
            }");

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.English).Series;

            series.Translations.Should().ContainSingle().Which.Title.Should().Be("Chainsaw Man (DE)");
        }

        [Test]
        public void should_not_set_original_title_for_unknown_original_language()
        {
            GivenSeriesResponse(@"{
                ""seriesId"": ""00000000-0000-0000-0000-000000001677"",
                ""title"": ""Chainsaw Man"",
                ""alternativeTitles"": [
                    { ""title"": ""Chainsaw Man"", ""titleType"": 0, ""language"": ""en"", ""isLocalisation"": true }
                ]
            }");

            Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.English).Series.OriginalTitle.Should().BeNull();
        }

        [Test]
        public void should_localise_search_records_from_their_alternative_titles()
        {
            GivenSearchResponse(SeriesJson);

            Subject.SearchForNewSeries("chainsaw man", Language.German).Should().ContainSingle().Which.Title.Should().Be("Chainsaw Man (DE)");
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
