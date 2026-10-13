using System;
using System.Linq;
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
            GivenResponse(HttpStatusCode.OK, @"{ ""seriesId"": 1, ""title"": ""Series"", ""firstReleased"": ""2020"", ""lastReleased"": ""2024"" }");

            var series = Subject.GetSeriesInfo(1, Language.English).Series;

            series.FirstReleased.Should().Be(new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            series.LastReleased.Should().Be(new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        }

        [Test]
        public void should_map_work_replacements_and_stale_works()
        {
            var oldId = Guid.NewGuid();
            var newId = Guid.NewGuid();

            GivenResponse(HttpStatusCode.OK, $@"{{ ""seriesId"": 1, ""title"": ""Series"", ""worksStatus"": ""stale"", ""workReplacements"": [ {{ ""oldId"": ""{oldId}"", ""newId"": ""{newId}"" }} ] }}");

            var info = Subject.GetSeriesInfo(1, Language.English);

            info.WorkReplacements.Should().Equal(new NzbDrone.Core.MetadataSource.WorkReplacement(oldId, newId));
            info.WorksStale.Should().BeTrue();
        }

        [Test]
        public void should_keep_overview_only_translation()
        {
            GivenResponse(HttpStatusCode.OK, @"{ ""seriesId"": 1, ""title"": ""Series"", ""translations"": [ { ""language"": ""en"", ""title"": null, ""overview"": ""An overview."" } ] }");

            var translation = Subject.GetSeriesInfo(1, Language.English).Translations.Single();

            translation.Language.Should().Be(Language.English);
            translation.Title.Should().BeNull();
            translation.Overview.Should().Be("An overview.");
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
    }
}
