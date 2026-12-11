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
            ""overview"": ""Denji is a young man trapped in poverty."",
            ""originalLanguage"": ""ja"",
            ""titles"": [
                { ""title"": ""Chainsaw Man"", ""kind"": 0, ""language"": ""en"", ""note"": ""English"", ""primary"": true },
                { ""title"": ""Chensōman"", ""kind"": 2, ""language"": ""ja-Latn"", ""note"": ""Japanese (Romanized)"", ""primary"": true },
                { ""title"": ""チェンソーマン"", ""kind"": 1, ""language"": ""ja"", ""note"": ""Japanese"", ""primary"": true },
                { ""title"": ""Kettensägenmann"", ""kind"": 3, ""language"": ""de"", ""note"": ""Deutsch"", ""primary"": false },
                { ""title"": ""Chainsaw Man (DE)"", ""kind"": 3, ""language"": ""de"", ""note"": ""Deutsch"", ""primary"": true, ""overview"": ""Denji ist ein junger Mann."" },
                { ""title"": ""Homem Motosserra"", ""kind"": 3, ""language"": ""pt-br"", ""note"": ""Português (Brasil)"", ""primary"": true },
                { ""title"": ""鏈鋸人"", ""kind"": 3, ""language"": ""zh-Hant"", ""note"": ""中文 (繁體)"", ""primary"": true },
                { ""title"": ""Unknown"", ""kind"": 3, ""language"": ""xx"", ""note"": ""Unknown (unknown)"" },
                { ""title"": """", ""kind"": 3, ""language"": ""fr"", ""note"": ""Français"" },
                { ""title"": ""Abbreviation"", ""kind"": 5, ""language"": ""it"", ""primary"": true }
            ]
        }";

        private HttpRequest _lastRequest;

        [SetUp]
        public void Setup()
        {
            Mocker.GivenGutterTestApi();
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
        public void should_not_use_abbreviation_as_translation()
        {
            GivenSeriesResponse(SeriesJson);

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.Italian).Series;

            series.Translations.Should().NotContain(t => t.Language == Language.Italian);
            series.Title.Should().Be(series.MainTitle);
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
        public void should_prefer_primary_title_for_reader_language_and_native_title_as_original_title()
        {
            GivenSeriesResponse(@"{
                ""seriesId"": ""00000000-0000-0000-0000-000000001677"",
                ""originalLanguage"": ""ja"",
                ""titles"": [
                    { ""title"": ""Series Title JA (New Edition)"", ""kind"": 3, ""language"": ""ja"", ""primary"": true },
                    { ""title"": ""Series Title JA"", ""kind"": 1, ""language"": ""ja"" }
                ]
            }");

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.Japanese).Series;

            series.Title.Should().Be("Series Title JA (New Edition)");
            series.OriginalTitle.Should().Be("Series Title JA");
        }

        [Test]
        public void should_handle_series_with_only_english_title()
        {
            GivenSeriesResponse(@"{ ""seriesId"": ""00000000-0000-0000-0000-000000001677"", ""titles"": [ { ""title"": ""Chainsaw Man"", ""language"": ""en"", ""kind"": 0, ""primary"": true } ], ""originalLanguage"": ""ja"" }");

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.German).Series;

            series.Title.Should().Be("Chainsaw Man");
            series.Translations.Should().ContainSingle().Which.Language.Should().Be(Language.English);
            series.OriginalTitle.Should().BeNull();
            series.CleanOriginalTitle.Should().BeNull();
        }

        [Test]
        public void should_report_translations_when_gutter_sends_titles()
        {
            GivenSeriesResponse(SeriesJson);

            Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.German).Translations.Should().HaveCount(4);
        }

        [Test]
        public void should_skip_titles_without_language_and_keep_first_per_language()
        {
            GivenSeriesResponse(@"{
                ""seriesId"": ""00000000-0000-0000-0000-000000001677"",
                ""originalLanguage"": ""ja"",
                ""titles"": [
                    { ""title"": ""No Language"", ""kind"": 3 },
                    { ""title"": ""Chainsaw Man (DE)"", ""kind"": 3, ""language"": ""de"", ""primary"": true },
                    { ""title"": ""Kettensägenmann"", ""kind"": 3, ""language"": ""de"" }
                ]
            }");

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.English).Series;

            series.Translations.Should().ContainSingle().Which.Title.Should().Be("Chainsaw Man (DE)");
        }

        [Test]
        public void should_not_use_non_primary_title_as_translation()
        {
            GivenSeriesResponse(@"{
                ""seriesId"": ""00000000-0000-0000-0000-000000000001"",
                ""originalLanguage"": ""ja"",
                ""titles"": [
                    { ""title"": ""Series Title"", ""kind"": 0, ""language"": ""en"", ""primary"": true },
                    { ""title"": ""Series Alias"", ""kind"": 4, ""language"": ""nl"" }
                ]
            }");

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.Dutch).Series;

            series.Translations.Should().NotContain(t => t.Title == "Series Alias");
            series.Title.Should().Be("Series Title");
        }

        [Test]
        public void should_keep_overview_of_language_without_primary_title()
        {
            GivenSeriesResponse(@"{
                ""seriesId"": ""00000000-0000-0000-0000-000000000001"",
                ""overview"": ""Overview"",
                ""originalLanguage"": ""ja"",
                ""titles"": [
                    { ""title"": ""Series Title"", ""kind"": 0, ""language"": ""en"", ""primary"": true },
                    { ""title"": ""Series Alias"", ""kind"": 4, ""language"": ""nl"", ""overview"": ""Overview NL"" }
                ]
            }");

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.Dutch).Series;

            series.Title.Should().Be("Series Title");
            series.Overview.Should().Be("Overview NL");
        }

        [Test]
        public void should_not_set_original_title_for_unknown_original_language()
        {
            GivenSeriesResponse(@"{
                ""seriesId"": ""00000000-0000-0000-0000-000000001677"",
                ""titles"": [
                    { ""title"": ""Chainsaw Man"", ""kind"": 0, ""language"": ""en"", ""primary"": true }
                ]
            }");

            Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000001677"), Language.English).Series.OriginalTitle.Should().BeNull();
        }

        [Test]
        public void should_localise_search_records_from_their_titles()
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
