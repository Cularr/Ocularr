using System;
using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Notifications.Komga;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.NotificationTests.Komga
{
    [TestFixture]
    public class KomgaProxyFixture : CoreTest<KomgaProxy>
    {
        private KomgaSettings _settings;

        [SetUp]
        public void Setup()
        {
            _settings = new KomgaSettings
            {
                Host = "localhost",
                Port = 25600,
                ApiKey = "test-api-key",
                UseSsl = false
            };

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(It.IsAny<int>()))
                  .Returns(new List<ExternalLink>());
        }

        [Test]
        public void should_scan_specific_library()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Post(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), ""));

            Subject.ScanLibrary(_settings, "lib-123");

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Post(It.Is<HttpRequest>(r =>
                      r.Url.ToString().Contains("/api/v1/libraries/lib-123/scan"))),
                      Times.Once());
        }

        [Test]
        public void should_use_api_key_header()
        {
            HttpRequest capturedRequest = null;

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Post(It.IsAny<HttpRequest>()))
                  .Callback<HttpRequest>(r => capturedRequest = r)
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), ""));

            Subject.ScanLibrary(_settings, "lib-1");

            capturedRequest.Should().NotBeNull();
            capturedRequest.Headers.GetValues("X-API-Key").Should().Contain("test-api-key");
        }

        [Test]
        public void should_use_ssl_when_configured()
        {
            _settings.UseSsl = true;

            HttpRequest capturedRequest = null;

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Post(It.IsAny<HttpRequest>()))
                  .Callback<HttpRequest>(r => capturedRequest = r)
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), ""));

            Subject.ScanLibrary(_settings, "lib-1");

            capturedRequest.Should().NotBeNull();
            capturedRequest.Url.ToString().Should().StartWith("https://");
        }

        [Test]
        public void should_use_http_when_ssl_disabled()
        {
            _settings.UseSsl = false;

            HttpRequest capturedRequest = null;

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Post(It.IsAny<HttpRequest>()))
                  .Callback<HttpRequest>(r => capturedRequest = r)
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), ""));

            Subject.ScanLibrary(_settings, "lib-1");

            capturedRequest.Should().NotBeNull();
            capturedRequest.Url.ToString().Should().StartWith("http://");
        }

        [Test]
        public void should_get_libraries()
        {
            var json = "[{\"id\":\"lib-1\",\"name\":\"Comics\",\"root\":\"/comics\",\"unavailable\":false}]";

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get<List<KomgaLibraryResource>>(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse<List<KomgaLibraryResource>>(
                      new HttpResponse(r, new HttpHeader(), json)));

            var result = Subject.GetLibraries(_settings);

            result.Should().HaveCount(1);
            result[0].Id.Should().Be("lib-1");
            result[0].Name.Should().Be("Comics");
        }

        [Test]
        public void should_return_null_when_series_not_found()
        {
            var series = Builder<Series>.CreateNew()
                                        .With(s => s.Title = "Unknown Series")
                                        .Build();

            var json = "{\"content\":[],\"totalElements\":0,\"totalPages\":0,\"number\":0,\"size\":20}";

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get<KomgaPageResource<KomgaSeriesResource>>(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse<KomgaPageResource<KomgaSeriesResource>>(
                      new HttpResponse(r, new HttpHeader(), json)));

            var result = Subject.FindSeries(_settings, series);

            result.Should().BeNull();
        }

        [Test]
        public void should_parse_multiple_libraries()
        {
            var json = @"[
                {""id"":""lib-1"",""name"":""Comics"",""root"":""/comics"",""unavailable"":false},
                {""id"":""lib-2"",""name"":""Manga"",""root"":""/manga"",""unavailable"":false},
                {""id"":""lib-3"",""name"":""Webtoons"",""root"":""/webtoons"",""unavailable"":false}
            ]";

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get<List<KomgaLibraryResource>>(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse<List<KomgaLibraryResource>>(
                      new HttpResponse(r, new HttpHeader(), json)));

            var result = Subject.GetLibraries(_settings);

            result.Should().HaveCount(3);
            result[0].Id.Should().Be("lib-1");
            result[0].Name.Should().Be("Comics");
            result[1].Id.Should().Be("lib-2");
            result[1].Name.Should().Be("Manga");
            result[2].Id.Should().Be("lib-3");
            result[2].Name.Should().Be("Webtoons");
        }

        [Test]
        public void should_match_series_by_baka_id()
        {
            var series = Builder<Series>.CreateNew()
                                        .With(s => s.Id = 1)
                                        .With(s => s.Title = "Test Series")
                                        .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000012345"))
                                        .Build();

            var json = @"{
                ""content"": [{
                    ""id"": ""series-1"",
                    ""libraryId"": ""lib-1"",
                    ""name"": ""Other Series"",
                    ""booksCount"": 10,
                    ""metadata"": {
                        ""title"": ""Other Series"",
                        ""titleSort"": ""Other Series"",
                        ""links"": [
                            { ""label"": ""Baka-Updates"", ""url"": ""https://www.mangaupdates.com/series/12345"" }
                        ]
                    }
                }],
                ""totalElements"": 1,
                ""totalPages"": 1,
                ""number"": 0,
                ""size"": 50
            }";

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(1))
                  .Returns(new List<ExternalLink> { new ExternalLink { SeriesId = 1, Name = "MangaBaka", ExternalId = "12345" } });

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get<KomgaPageResource<KomgaSeriesResource>>(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse<KomgaPageResource<KomgaSeriesResource>>(
                      new HttpResponse(r, new HttpHeader(), json)));

            var result = Subject.FindSeries(_settings, series);

            result.Should().NotBeNull();
            result.Id.Should().Be("series-1");
            result.LibraryId.Should().Be("lib-1");
            Mocker.GetMock<ISeriesExternalLinkService>().Verify(v => v.FindBySeriesIdAndName(It.IsAny<int>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_match_series_by_name_fallback()
        {
            var series = Builder<Series>.CreateNew()
                                        .With(s => s.Id = 1)
                                        .With(s => s.Title = "Test Series")
                                        .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000099999"))
                                        .Build();

            var json = @"{
                ""content"": [{
                    ""id"": ""series-1"",
                    ""libraryId"": ""lib-1"",
                    ""name"": ""Test Series"",
                    ""booksCount"": 10,
                    ""metadata"": {
                        ""title"": ""Test Series"",
                        ""titleSort"": ""Test Series"",
                        ""links"": []
                    }
                }],
                ""totalElements"": 1,
                ""totalPages"": 1,
                ""number"": 0,
                ""size"": 50
            }";

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get<KomgaPageResource<KomgaSeriesResource>>(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse<KomgaPageResource<KomgaSeriesResource>>(
                      new HttpResponse(r, new HttpHeader(), json)));

            var result = Subject.FindSeries(_settings, series);

            result.Should().NotBeNull();
            result.Id.Should().Be("series-1");
            result.Name.Should().Be("Test Series");
        }

        [Test]
        public void should_return_null_when_no_match_found()
        {
            var series = Builder<Series>.CreateNew()
                                        .With(s => s.Id = 1)
                                        .With(s => s.Title = "Unknown Series")
                                        .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000099999"))
                                        .Build();

            var json = @"{
                ""content"": [{
                    ""id"": ""series-1"",
                    ""libraryId"": ""lib-1"",
                    ""name"": ""Different Series"",
                    ""booksCount"": 10,
                    ""metadata"": {
                        ""title"": ""Different Series"",
                        ""titleSort"": ""Different Series"",
                        ""links"": [
                            { ""label"": ""Baka-Updates"", ""url"": ""https://www.mangaupdates.com/series/11111"" }
                        ]
                    }
                }],
                ""totalElements"": 1,
                ""totalPages"": 1,
                ""number"": 0,
                ""size"": 50
            }";

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get<KomgaPageResource<KomgaSeriesResource>>(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse<KomgaPageResource<KomgaSeriesResource>>(
                      new HttpResponse(r, new HttpHeader(), json)));

            var result = Subject.FindSeries(_settings, series);

            result.Should().BeNull();
        }
    }
}
