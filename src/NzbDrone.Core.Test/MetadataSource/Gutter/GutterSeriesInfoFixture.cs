using System;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text.Json.Serialization.Metadata;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource.Gutter;
using NzbDrone.Core.MetadataSource.Gutter.Resource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MetadataSource.Gutter
{
    [TestFixture]
    public class GutterSeriesInfoFixture : CoreTest<GutterProxy>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IGutterRequestBuilder>()
                  .Setup(s => s.GutterApi)
                  .Returns(new HttpRequestBuilder("http://gutter.test/v1/{route}").CreateFactory());
        }

        private void GivenResponse(HttpStatusCode statusCode, string json)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SeriesResource>>()))
                  .Returns<HttpRequest, JsonTypeInfo<SeriesResource>>((r, _) => new HttpResponseAot<SeriesResource>(new HttpResponse(r, new HttpHeader(), json, statusCode), GutterJsonContext.Default.SeriesResource));
        }

        [Test]
        public void should_parse_year_only_last_released()
        {
            GivenResponse(HttpStatusCode.OK, @"{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""firstReleased"": ""2020"", ""lastReleased"": ""2024"" }");

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English).Series;

            series.FirstReleased.Should().Be(new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            series.LastReleased.Should().Be(new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        }

        [Test]
        public void should_parse_month_only_released()
        {
            GivenResponse(HttpStatusCode.OK, @"{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""firstReleased"": ""1977-12"", ""lastReleased"": ""1984-03"" }");

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English).Series;

            series.FirstReleased.Should().Be(new DateTime(1977, 12, 1, 0, 0, 0, DateTimeKind.Utc));
            series.LastReleased.Should().Be(new DateTime(1984, 3, 1, 0, 0, 0, DateTimeKind.Utc));
            series.Year.Should().Be(1977);
        }

        [Test]
        public void should_keep_relationship_type_of_source_links()
        {
            GivenResponse(HttpStatusCode.OK, @"{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""externalLinks"": [ { ""name"": ""AniList"", ""externalId"": ""1"", ""url"": ""https://anilist.co/manga/1"", ""relationshipType"": 1 }, { ""name"": ""Wikipedia"", ""externalId"": ""Series"", ""url"": ""https://en.wikipedia.org/wiki/Series"", ""relationshipType"": 0 } ] }");

            var links = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English).ExternalLinks;

            links.Should().ContainSingle();
            links[0].Name.Should().Be("AniList");
            links[0].RelationshipType.Should().Be(RelationshipType.Source);
        }

        [Test]
        public void should_keep_source_links_without_url()
        {
            GivenResponse(HttpStatusCode.OK, @"{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""externalLinks"": [ { ""name"": ""OpenTome"", ""externalId"": ""abc-1"", ""relationshipType"": 1 }, { ""name"": ""Empty"", ""relationshipType"": 1 } ] }");

            var links = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English).ExternalLinks;

            links.Should().ContainSingle();
            links[0].Should().BeEquivalentTo(new { Name = "OpenTome", ExternalId = "abc-1", Url = (string)null });
        }

        [TestCase("2002-05-14", "2002-05-14")]
        [TestCase("2002-05", "2002-05-31")]
        [TestCase("2024-02", "2024-02-29")]
        [TestCase("2002", "2002-12-31")]
        [TestCase("9999-12", "9999-12-31")]
        [TestCase("9999", "9999-12-31")]
        [TestCase("05/2002", null)]
        [TestCase("2002-13", null)]
        [TestCase("abc", null)]
        public void should_release_partial_dates_at_end_of_period(string releaseDate, string expected)
        {
            GivenResponse(HttpStatusCode.OK, $@"{{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""works"": [ {{ ""id"": ""00000000-0000-0000-0000-000000000002"", ""countType"": ""main"", ""releaseDate"": ""{releaseDate}"" }} ] }}");

            var work = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English).Works.Single();

            work.ReleaseDate.Should().Be(releaseDate);
            work.ReleaseDateUtc.Should().Be(expected == null ? null : DateTime.ParseExact(expected, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal));
        }

        [TestCase("2024-05-01T15:00:00Z", "2024-05-01T15:00:00")]
        [TestCase("2024-05-01T15:00:00+09:00", "2024-05-01T06:00:00")]
        [TestCase("2024-05-01T15:00Z", "2024-05-01T15:00:00")]
        public void should_release_dates_with_time_at_that_time(string releaseDate, string expected)
        {
            GivenResponse(HttpStatusCode.OK, $@"{{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""works"": [ {{ ""id"": ""00000000-0000-0000-0000-000000000002"", ""countType"": ""main"", ""releaseDate"": ""{releaseDate}"" }} ] }}");

            var work = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English).Works.Single();

            work.ReleaseDate.Should().Be(releaseDate);
            work.ReleaseDateUtc.Should().Be(DateTime.SpecifyKind(DateTime.ParseExact(expected, "yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture), DateTimeKind.Utc));
            work.ReleaseDateUtc.Value.Kind.Should().Be(DateTimeKind.Utc);
        }

        [TestCase(@"""chapter""", WorkKind.Chapter)]
        [TestCase(@"""volume""", WorkKind.Volume)]
        [TestCase(@"""magazine""", WorkKind.Magazine)]
        [TestCase(@"""partial""", WorkKind.PartialChapter)]
        [TestCase("null", WorkKind.Unknown)]
        [TestCase(@"""other""", WorkKind.Unknown)]
        public void should_map_kind_of_work(string kind, WorkKind expected)
        {
            GivenResponse(HttpStatusCode.OK, $@"{{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""works"": [ {{ ""id"": ""00000000-0000-0000-0000-000000000002"", ""kind"": {kind}, ""countType"": ""main"" }} ] }}");

            var info = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English);

            info.Works.Single().Kind.Should().Be(expected);
        }

        [Test]
        public void should_not_take_work_kind_from_collection()
        {
            GivenResponse(HttpStatusCode.OK, @"{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""works"": [ { ""id"": ""00000000-0000-0000-0000-000000000002"", ""kind"": ""chapter"", ""countType"": ""main"" } ], ""collections"": [ { ""collectionId"": ""00000000-0000-0000-0000-000000000003"", ""kind"": ""volume"", ""workIds"": [ ""00000000-0000-0000-0000-000000000002"" ] } ] }");

            var info = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English);

            info.Works.Single().Kind.Should().Be(WorkKind.Chapter);
            info.Collections.Single().Collection.Kind.Should().Be(WorkKind.Volume);
        }

        [TestCase("manga", SeriesType.Manga, Order.Hierarchical)]
        [TestCase("", SeriesType.Unknown, Order.Hierarchical)]
        [TestCase("manhwa", SeriesType.Manhwa, Order.Sequential)]
        [TestCase("manhua", SeriesType.Manhua, Order.Sequential)]
        [TestCase("comic", SeriesType.Comic, Order.Sequential)]
        [TestCase("doujinshi", SeriesType.Doujinshi, Order.Sequential)]
        [TestCase("one-shot", SeriesType.OneShot, Order.Sequential)]
        [TestCase("magazine", SeriesType.Magazine, Order.Chronological)]
        public void should_default_ordering_by_series_type(string type, SeriesType seriesType, Order ordering)
        {
            GivenResponse(HttpStatusCode.OK, $@"{{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""type"": ""{type}"" }}");

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English).Series;

            series.SeriesType.Should().Be(seriesType);
            series.Ordering.Should().Be(ordering);
        }

        [Test]
        public void should_not_guess_partial_chapters_from_bindings()
        {
            GivenResponse(HttpStatusCode.OK, @"{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""works"": [ { ""id"": ""00000000-0000-0000-0000-000000000002"", ""kind"": ""volume"", ""countType"": ""main"", ""number"": 21 }, { ""id"": ""00000000-0000-0000-0000-000000000003"", ""kind"": ""chapter"", ""countType"": ""main"", ""number"": 180 }, { ""id"": ""00000000-0000-0000-0000-000000000004"", ""kind"": ""chapter"", ""countType"": ""main"", ""number"": 180.1 }, { ""id"": ""00000000-0000-0000-0000-000000000005"", ""kind"": ""partial"", ""countType"": ""main"", ""number"": 180.2 } ], ""bindings"": [ { ""parentWorkId"": ""00000000-0000-0000-0000-000000000002"", ""childWorkId"": ""00000000-0000-0000-0000-000000000003"" }, { ""parentWorkId"": ""00000000-0000-0000-0000-000000000003"", ""childWorkId"": ""00000000-0000-0000-0000-000000000004"" }, { ""parentWorkId"": ""00000000-0000-0000-0000-000000000003"", ""childWorkId"": ""00000000-0000-0000-0000-000000000005"" } ] }");

            var info = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English);

            info.Works.Select(w => w.Kind).Should().Equal(WorkKind.Volume, WorkKind.Chapter, WorkKind.Chapter, WorkKind.PartialChapter);
            info.Bindings.Should().HaveCount(3);
        }

        [Test]
        public void should_map_magazine_collection_with_magazine_works()
        {
            GivenResponse(HttpStatusCode.OK, @"{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""works"": [ { ""id"": ""00000000-0000-0000-0000-000000000002"", ""kind"": ""magazine"", ""countType"": ""main"" } ], ""collections"": [ { ""collectionId"": ""00000000-0000-0000-0000-000000000003"", ""kind"": ""magazine"", ""workIds"": [ ""00000000-0000-0000-0000-000000000002"" ] } ] }");

            var info = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English);

            info.Works.Single().Kind.Should().Be(WorkKind.Magazine);
            info.Collections.Single().Collection.Kind.Should().Be(WorkKind.Magazine);
        }

        [Test]
        public void should_map_work_replacements_and_stale_works()
        {
            var oldId = Guid.NewGuid();
            var newId = Guid.NewGuid();

            GivenResponse(HttpStatusCode.OK, $@"{{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""worksStatus"": ""stale"", ""workReplacements"": [ {{ ""oldId"": ""{oldId}"", ""newId"": ""{newId}"" }} ] }}");

            var info = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English);

            info.WorkReplacements.Should().Equal(new NzbDrone.Core.MetadataSource.WorkReplacement(oldId, newId));
            info.WorksStale.Should().BeTrue();
        }

        [TestCase("baka:4088")]
        [TestCase("bakaid: 4088 ")]
        [TestCase("mb:4088")]
        [TestCase("mbid:4088")]
        [TestCase("MangaBaka:4088")]
        [TestCase("mangabakaid:4088")]
        public void should_look_up_baka_id_by_mangabaka_prefix(string term)
        {
            GivenResponse(HttpStatusCode.OK, @"{ ""seriesId"": ""00000000-0000-0000-0000-000000004088"", ""title"": ""One Punch-Man"" }");

            Subject.SearchForNewSeries(term, Language.English).Should().ContainSingle(s => s.Title == "One Punch-Man");

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Get(It.Is<HttpRequest>(r => r.Url.FullUri.Contains("series/MangaBaka/4088")), It.IsAny<JsonTypeInfo<SeriesResource>>()), Times.Once());
        }

        [Test]
        public void should_throw_when_baka_id_lookup_returns_invalid_response()
        {
            GivenResponse(HttpStatusCode.OK, "not json");

            Assert.Throws<GutterException>(() => Subject.SearchForNewSeries("baka:4088", Language.English));
            ExceptionVerification.ExpectedWarns(1);
        }

        [TestCase("bakaid:")]
        [TestCase("mb:")]
        [TestCase("mangabaka: abc")]
        [TestCase("bakaid: 0")]
        [TestCase("bakaid: -12")]
        [TestCase("bakaid: 99999999999999999999")]
        public void should_not_look_up_invalid_baka_id(string term)
        {
            Subject.SearchForNewSeries(term, Language.English).Should().BeEmpty();

            Mocker.GetMock<IHttpClient>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_return_no_match_when_external_id_is_not_mapped()
        {
            GivenResponse(HttpStatusCode.NotFound, @"{ ""message"": ""Not found"" }");

            Subject.SearchForNewSeriesByExternalId("anilist", "1", Language.English).Should().BeEmpty();
        }

        [Test]
        public void should_return_no_match_and_warn_when_lookup_is_rejected()
        {
            GivenResponse(HttpStatusCode.BadRequest, @"{ ""message"": ""Invalid"", ""errors"": [] }");

            Subject.SearchForNewSeriesByExternalId("anime news network", "1", Language.English).Should().BeEmpty();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_throw_when_gutter_cannot_be_reached()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SeriesResource>>()))
                  .Throws(new System.Net.Http.HttpRequestException("Connection refused"));

            Assert.Throws<GutterException>(() => Subject.SearchForNewSeriesByExternalId("anilist", "1", Language.English));
            ExceptionVerification.ExpectedWarns(1);
        }

        [TestCase(HttpStatusCode.ServiceUnavailable)]
        [TestCase(HttpStatusCode.InternalServerError)]
        public void should_throw_when_lookup_fails_temporarily(HttpStatusCode statusCode)
        {
            GivenResponse(statusCode, @"{ ""message"": ""Unavailable"" }");

            Assert.Throws<GutterException>(() => Subject.SearchForNewSeriesByExternalId("anilist", "1", Language.English));
            ExceptionVerification.ExpectedWarns(1);
        }

        [TestCase(@"""[nn]""", null)]
        [TestCase(@"""1A""", "1A")]
        public void should_treat_no_number_label_as_missing(string label, string expected)
        {
            GivenResponse(HttpStatusCode.OK, $@"{{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""works"": [ {{ ""id"": ""00000000-0000-0000-0000-000000000002"", ""numberLabel"": {label}, ""countType"": ""main"" }} ] }}");

            var info = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English);

            info.Works.Single().NumberLabel.Should().Be(expected);
        }

        [TestCase(@"""4088725093""", "9784088725093")]
        [TestCase(@"""978-4-08-872509-3""", "9784088725093")]
        [TestCase(@"""not an isbn""", null)]
        [TestCase("null", null)]
        public void should_map_work_isbn_as_isbn13(string isbn, string expected)
        {
            GivenResponse(HttpStatusCode.OK, $@"{{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""works"": [ {{ ""id"": ""00000000-0000-0000-0000-000000000002"", ""isbn"": {isbn}, ""countType"": ""main"" }} ] }}");

            var info = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English);

            info.Works.Single().Isbn.Should().Be(expected);
        }

        [Test]
        public void should_map_source_links_of_works()
        {
            GivenResponse(HttpStatusCode.OK, @"{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""works"": [ { ""id"": ""00000000-0000-0000-0000-000000000002"", ""countType"": ""main"", ""externalLinks"": [ { ""name"": ""Comic Vine"", ""externalId"": ""140529"", ""url"": ""https://comicvine.gamespot.com/issue/4000-140529/"", ""relationshipType"": 1 }, { ""name"": ""OpenTome"", ""externalId"": ""abc-1"", ""relationshipType"": 1 }, { ""name"": ""Wikipedia"", ""externalId"": ""Issue"", ""url"": ""https://en.wikipedia.org/wiki/Issue"", ""relationshipType"": 0 } ] } ] }");

            var links = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English).Works.Single().ExternalLinks;

            links.Select(l => l.Name).Should().Equal("Comic Vine", "OpenTome");
            links[1].Url.Should().BeNull();
        }

        [TestCase(@"[ { ""language"": ""ja"", ""title"": ""Japanese"" }, { ""language"": ""en"", ""title"": ""English"" }, { ""language"": ""de"", ""title"": ""German"" } ]", "German")]
        [TestCase(@"[ { ""language"": ""ja"", ""title"": ""Japanese"" }, { ""language"": ""en"", ""title"": ""English"" } ]", "English")]
        [TestCase(@"[ { ""language"": ""de"", ""title"": "" "" }, { ""language"": ""ja"", ""title"": ""Japanese"" } ]", "Japanese")]
        [TestCase(@"[ { ""language"": ""fr"", ""title"": ""French"" } ]", "Plain")]
        [TestCase("null", "Plain")]
        public void should_pick_work_title_by_selected_then_english_then_native_language(string titles, string expected)
        {
            GivenResponse(HttpStatusCode.OK, $@"{{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""originalLanguage"": ""ja"", ""works"": [ {{ ""id"": ""00000000-0000-0000-0000-000000000002"", ""title"": ""Plain"", ""titles"": {titles}, ""countType"": ""main"" }} ] }}");

            var info = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.German);

            info.Works.Single().Title.Should().Be(expected);
        }

        [Test]
        public void should_pick_work_title_by_region_language()
        {
            GivenResponse(HttpStatusCode.OK, @"{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""originalLanguage"": ""ja"", ""works"": [ { ""id"": ""00000000-0000-0000-0000-000000000002"", ""title"": ""Plain"", ""titles"": [ { ""language"": ""en"", ""title"": ""English"" }, { ""language"": ""pt-BR"", ""title"": ""Brazilian"" } ], ""countType"": ""main"" } ] }");

            var info = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.PortugueseBrazil);

            info.Works.Single().Title.Should().Be("Brazilian");
        }

        [Test]
        public void should_keep_main_title_and_first_title_per_language()
        {
            GivenResponse(HttpStatusCode.OK, @"{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""originalLanguage"": ""ja"", ""works"": [ { ""id"": ""00000000-0000-0000-0000-000000000002"", ""title"": ""Plain"", ""titles"": [ { ""language"": ""en"", ""title"": "" English "" }, { ""language"": ""en-US"", ""title"": ""American"" }, { ""language"": ""xx"", ""title"": ""Unknown"" }, { ""language"": ""de"", ""title"": "" "" }, { ""language"": ""zh-Hant"", ""title"": ""Traditional"" }, { ""language"": ""ja"", ""title"": ""Japanese"" } ], ""countType"": ""main"" } ] }");

            var work = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.German).Works.Single();

            work.MainTitle.Should().Be("Plain");
            work.Title.Should().Be("English");
            work.Titles.Select(t => (t.Language, t.Title)).Should().Equal((Language.English, "English"), (Language.Japanese, "Japanese"));
        }

        [Test]
        public void should_keep_main_series_title_and_overview()
        {
            GivenResponse(HttpStatusCode.OK, @"{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""overview"": ""Plain overview"", ""originalLanguage"": ""ja"", ""alternativeTitles"": [ { ""title"": ""Serie"", ""language"": ""de"", ""titleType"": 3, ""overview"": ""Deutsch"" } ] }");

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.German).Series;

            series.Title.Should().Be("Serie");
            series.Overview.Should().Be("Deutsch");
            series.MainTitle.Should().Be("Series");
            series.MainOverview.Should().Be("Plain overview");
        }

        [TestCase(@"""manga""", SeriesType.Manga)]
        [TestCase(@"""manhwa""", SeriesType.Manhwa)]
        [TestCase(@"""manhua""", SeriesType.Manhua)]
        [TestCase(@"""comic""", SeriesType.Comic)]
        [TestCase(@"""doujinshi""", SeriesType.Doujinshi)]
        [TestCase(@"""oneshot""", SeriesType.OneShot)]
        [TestCase(@"""one-shot""", SeriesType.OneShot)]
        [TestCase(@"""MaNgA""", SeriesType.Manga)]
        [TestCase(@"""  manga  """, SeriesType.Manga)]
        [TestCase(@"""novel""", SeriesType.Novel)]
        [TestCase(@"""""", SeriesType.Unknown)]
        [TestCase("null", SeriesType.Unknown)]
        [TestCase(@"""unknown-type""", SeriesType.Unknown)]
        public void should_map_series_type(string type, SeriesType expected)
        {
            GivenResponse(HttpStatusCode.OK, $@"{{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""title"": ""Series"", ""type"": {type} }}");

            var series = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English).Series;

            series.SeriesType.Should().Be(expected);
        }
    }
}
