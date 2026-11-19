using System;
using System.Collections.Generic;
using System.Text;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cloud;
using NzbDrone.Common.Http;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.AniList;
using NzbDrone.Core.ImportLists.AniList.List;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.AniList
{
    [TestFixture]
    public class AniListImportFixture : CoreTest
    {
        private AniListImport _subject;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IOcularrCloudRequestBuilder>(new OcularrCloudRequestBuilder());

            _subject = Mocker.Resolve<AniListImport>();
            _subject.Definition = new ImportListDefinition
            {
                Settings = new AniListSettings
                {
                    Username = "user",
                    AccessToken = "access",
                    RefreshToken = "refresh",
                    Expires = DateTime.UtcNow.AddDays(-1)
                }
            };
        }

        [Test]
        public void should_start_oauth_through_system_service()
        {
            var callbackUrl = "http://localhost:8989/oauth.html";

            var result = _subject.RequestAction("startOAuth", new Dictionary<string, string> { { "callbackUrl", callbackUrl } });

            result.GetType().GetProperty("OauthUrl").GetValue(result).Should()
                  .Be($"https://system.ocularr.ink/v1/oauth/anilist/authorize?state={Uri.EscapeDataString(callbackUrl)}");
        }

        [Test]
        public void should_renew_expired_token_through_system_service()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Post<RefreshRequestResponse>(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse<RefreshRequestResponse>(new HttpResponse(r, new HttpHeader(), "{ \"access_token\": \"new\", \"expires_in\": 3600, \"refresh_token\": \"next\" }")));

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), "{ \"data\": { \"Page\": { \"pageInfo\": { \"currentPage\": 1, \"lastPage\": 1, \"hasNextPage\": false }, \"mediaList\": [] } } }"));

            _subject.Fetch();

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Post<RefreshRequestResponse>(It.Is<HttpRequest>(r => r.Url.FullUri == "https://system.ocularr.ink/v1/oauth/anilist/renew" && r.Headers.ContentType == "application/x-www-form-urlencoded" && r.ContentSummary == null && Encoding.UTF8.GetString(r.ContentData) == "refresh_token=refresh")), Times.Once());
        }
    }
}
