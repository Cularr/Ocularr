using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cloud;
using NzbDrone.Common.Http;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.MangaBaka;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ImportListTests.MangaBaka
{
    [TestFixture]
    public class MangaBakaImportFixture : CoreTest<MangaBakaImport>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IOcularrCloudRequestBuilder>(new OcularrCloudRequestBuilder());

            Subject.Definition = new ImportListDefinition
            {
                Settings = new MangaBakaSettings
                {
                    AccessToken = "access",
                    RefreshToken = "refresh",
                    Expires = DateTime.UtcNow.AddDays(1)
                }
            };
        }

        private void GivenLibrary(string data)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), $"{{ \"status\": 200, \"data\": [{data}] }}"));
        }

        [Test]
        public void should_start_oauth_through_system_service()
        {
            var callbackUrl = "http://localhost:8989/oauth.html";

            var result = Subject.RequestAction("startOAuth", new Dictionary<string, string> { { "callbackUrl", callbackUrl } });

            result.GetType().GetProperty("OauthUrl").GetValue(result).Should()
                  .Be($"https://system.ocularr.ink/v1/oauth/mangabaka/authorize?state={Uri.EscapeDataString(callbackUrl)}");
        }

        [Test]
        public void should_renew_expired_token_through_system_service()
        {
            ((MangaBakaSettings)Subject.Definition.Settings).Expires = DateTime.UtcNow.AddDays(-1);

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Post<ImportListAuthToken>(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse<ImportListAuthToken>(new HttpResponse(r, new HttpHeader(), "{ \"access_token\": \"new\", \"expires_in\": 604800, \"refresh_token\": \"next\" }")));

            GivenLibrary(string.Empty);

            Subject.Fetch();

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Post<ImportListAuthToken>(It.Is<HttpRequest>(r => r.Url.FullUri == "https://system.ocularr.ink/v1/oauth/mangabaka/renew" && r.Headers.ContentType == "application/x-www-form-urlencoded" && r.ContentSummary == null && Encoding.UTF8.GetString(r.ContentData) == "refresh_token=refresh")), Times.Once());
        }

        [Test]
        public void should_renew_long_tokens_url_encoded_without_logging_them()
        {
            var settings = (MangaBakaSettings)Subject.Definition.Settings;
            settings.Expires = DateTime.UtcNow.AddDays(-1);
            settings.RefreshToken = new string('A', 2000) + "=";

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Post<ImportListAuthToken>(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse<ImportListAuthToken>(new HttpResponse(r, new HttpHeader(), "{ \"access_token\": \"new\", \"expires_in\": 604800 }")));

            GivenLibrary(string.Empty);

            Subject.Fetch();

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Post<ImportListAuthToken>(It.Is<HttpRequest>(r => r.Headers.ContentType == "application/x-www-form-urlencoded" && r.ContentSummary == null && Encoding.UTF8.GetString(r.ContentData) == "refresh_token=" + new string('A', 2000) + "%3D")), Times.Once());
        }

        [Test]
        public void should_fail_fetch_when_token_renewal_cannot_connect()
        {
            ((MangaBakaSettings)Subject.Definition.Settings).Expires = DateTime.UtcNow.AddMinutes(1);

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Post<ImportListAuthToken>(It.IsAny<HttpRequest>()))
                  .Throws(new System.Net.Http.HttpRequestException("Name or service not known"));

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => throw new HttpException(new HttpResponse(r, new HttpHeader(), "{}", HttpStatusCode.Unauthorized)));

            var result = Subject.Fetch();

            result.AnyFailure.Should().BeTrue();
            ExceptionVerification.ExpectedWarns(2);
        }

        [Test]
        public void should_fail_fetch_when_token_renewal_fails()
        {
            ((MangaBakaSettings)Subject.Definition.Settings).Expires = DateTime.UtcNow.AddMinutes(1);

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Post<ImportListAuthToken>(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => throw new HttpException(new HttpResponse(r, new HttpHeader(), "{}", HttpStatusCode.InternalServerError)));

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => throw new HttpException(new HttpResponse(r, new HttpHeader(), "{}", HttpStatusCode.Unauthorized)));

            var result = Subject.Fetch();

            result.AnyFailure.Should().BeTrue();
            ExceptionVerification.ExpectedWarns(2);
        }

        [Test]
        public void should_keep_distinct_series_without_titles()
        {
            GivenLibrary("{ \"series_id\": 377 }, { \"series_id\": 1 }, { \"series_id\": 377 }");

            var result = Subject.Fetch();

            result.Series.Should().HaveCount(2);
        }

        [Test]
        public void should_keep_distinct_series_with_the_same_title()
        {
            GivenLibrary("{ \"series_id\": 10, \"Series\": { \"title\": \"Same\" } }, { \"series_id\": 11, \"Series\": { \"title\": \"Same\" } }");

            var result = Subject.Fetch();

            result.Series.Should().HaveCount(2);
        }
    }
}
