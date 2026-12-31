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
using NzbDrone.Core.ImportLists.AniSearch;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ImportListTests.AniSearch
{
    [TestFixture]
    public class AniSearchImportFixture : CoreTest<AniSearchImport>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IOcularrCloudRequestBuilder>(new OcularrCloudRequestBuilder());

            Subject.Definition = new ImportListDefinition
            {
                Id = 3,
                Settings = new AniSearchSettings
                {
                    AccessToken = "access",
                    RefreshToken = "refresh",
                    Expires = DateTime.UtcNow.AddHours(1)
                }
            };
        }

        private void GivenRatings(string data)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), $"[{data}]"));
        }

        [Test]
        public void should_start_oauth_through_system_service()
        {
            var callbackUrl = "http://localhost:8989/oauth.html";

            var result = Subject.RequestAction("startOAuth", new Dictionary<string, string> { { "callbackUrl", callbackUrl } });

            result.GetType().GetProperty("OauthUrl").GetValue(result).Should()
                  .Be($"https://system.ocularr.ink/v1/oauth/anisearch/authorize?state={Uri.EscapeDataString(callbackUrl)}");
        }

        [Test]
        public void should_map_oauth_token()
        {
            var result = Subject.RequestAction("getOAuthToken", new Dictionary<string, string>
            {
                { "access_token", "new" },
                { "expires_in", "3600" },
                { "refresh_token", "next" }
            });

            result.GetType().GetProperty("accessToken").GetValue(result).Should().Be("new");
            result.GetType().GetProperty("refreshToken").GetValue(result).Should().Be("next");
            ((DateTime)result.GetType().GetProperty("expires").GetValue(result)).Should().BeCloseTo(DateTime.UtcNow.AddHours(1), TimeSpan.FromMinutes(1));
        }

        [Test]
        public void should_renew_and_store_rotated_refresh_token()
        {
            ((AniSearchSettings)Subject.Definition.Settings).Expires = DateTime.UtcNow.AddMinutes(1);

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Post<ImportListAuthToken>(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse<ImportListAuthToken>(new HttpResponse(r, new HttpHeader(), "{ \"access_token\": \"new\", \"expires_in\": 3600, \"refresh_token\": \"next\" }")));

            GivenRatings(string.Empty);

            Subject.Fetch();

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Post<ImportListAuthToken>(It.Is<HttpRequest>(r => r.Url.FullUri == "https://system.ocularr.ink/v1/oauth/anisearch/renew" && r.Headers.ContentType == "application/x-www-form-urlencoded" && r.ContentSummary == null && Encoding.UTF8.GetString(r.ContentData) == "refresh_token=refresh")), Times.Once());

            var settings = (AniSearchSettings)Subject.Definition.Settings;
            settings.AccessToken.Should().Be("new");
            settings.RefreshToken.Should().Be("next");
            Mocker.GetMock<IImportListRepository>().Verify(v => v.UpdateSettings(It.IsAny<ImportListDefinition>()), Times.Once());
        }

        [Test]
        public void should_keep_distinct_entries_without_titles()
        {
            GivenRatings("{ \"id-anisearch\": 724, \"status\": \"ongoing\" }, { \"id-anisearch\": 1, \"status\": \"completed\" }, { \"id-anisearch\": 724, \"status\": \"ongoing\" }");

            var result = Subject.Fetch();

            result.Series.Should().HaveCount(2);
        }

        [Test]
        public void should_call_anisearch_without_renewing_when_testing_with_expired_token()
        {
            ((AniSearchSettings)Subject.Definition.Settings).Expires = DateTime.UtcNow.AddMinutes(-10);

            GivenRatings("{ \"id-anisearch\": 1, \"status\": \"ongoing\" }");

            Subject.Test().IsValid.Should().BeTrue();

            Mocker.GetMock<IHttpClient>().Verify(v => v.Post<ImportListAuthToken>(It.IsAny<HttpRequest>()), Times.Never());
            Mocker.GetMock<IHttpClient>().Verify(v => v.Execute(It.Is<HttpRequest>(r => r.Headers.GetSingleValue("Authorization") == "Bearer access")), Times.AtLeastOnce());
            Mocker.GetMock<IImportListRepository>().Verify(v => v.UpdateSettings(It.IsAny<ImportListDefinition>()), Times.Never());
        }

        [Test]
        public void should_fail_test_when_anisearch_rejects_expired_token()
        {
            ((AniSearchSettings)Subject.Definition.Settings).Expires = DateTime.UtcNow.AddMinutes(-10);

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), string.Empty, HttpStatusCode.Unauthorized));

            Subject.Test().IsValid.Should().BeFalse();

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_test_connection_with_valid_token()
        {
            GivenRatings("{ \"id-anisearch\": 1, \"status\": \"ongoing\" }");

            Subject.Test().IsValid.Should().BeTrue();

            Mocker.GetMock<IHttpClient>().Verify(v => v.Execute(It.Is<HttpRequest>(r => r.Headers.GetSingleValue("Authorization") == "Bearer access")), Times.AtLeastOnce());
        }

        [Test]
        public void should_require_refresh_token()
        {
            var settings = (AniSearchSettings)Subject.Definition.Settings;
            settings.RefreshToken = null;

            settings.Validate().Errors.Should().Contain(e => e.PropertyName == "SignIn");
        }

        [Test]
        public void should_not_renew_without_refresh_token()
        {
            var settings = (AniSearchSettings)Subject.Definition.Settings;
            settings.RefreshToken = null;
            settings.Expires = DateTime.UtcNow.AddMinutes(-10);

            GivenRatings(string.Empty);

            Assert.Throws<FluentValidation.ValidationException>(() => Subject.Fetch());

            Mocker.GetMock<IHttpClient>().Verify(v => v.Post<ImportListAuthToken>(It.IsAny<HttpRequest>()), Times.Never());
        }
    }
}
