using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cloud;
using NzbDrone.Common.Http;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.Bangumi;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.Bangumi
{
    [TestFixture]
    public class BangumiImportFixture : CoreTest<BangumiImport>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IOcularrCloudRequestBuilder>(new OcularrCloudRequestBuilder());

            Subject.Definition = new ImportListDefinition
            {
                Settings = new BangumiSettings
                {
                    Username = "sai"
                }
            };

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), "{ \"total\": 0, \"limit\": 50, \"offset\": 0, \"data\": [] }"));
        }

        [Test]
        public void should_fetch_public_collections_without_sign_in()
        {
            Subject.Fetch();

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Post<BangumiAuthToken>(It.IsAny<HttpRequest>()), Times.Never());
            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Execute(It.Is<HttpRequest>(r => r.Url.FullUri.StartsWith("https://api.bgm.tv/v0/users/sai/collections"))), Times.Once());
        }

        [Test]
        public void should_renew_expired_token_through_system_service()
        {
            var settings = (BangumiSettings)Subject.Definition.Settings;
            settings.AccessToken = "access";
            settings.RefreshToken = "refresh";
            settings.Expires = DateTime.UtcNow.AddDays(-1);

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Post<BangumiAuthToken>(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse<BangumiAuthToken>(new HttpResponse(r, new HttpHeader(), "{ \"access_token\": \"new\", \"expires_in\": 604800, \"refresh_token\": \"next\" }")));

            Subject.Fetch();

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Post<BangumiAuthToken>(It.Is<HttpRequest>(r => r.Url.FullUri == "https://system.ocularr.ink/v1/oauth/bangumi/renew" && Encoding.UTF8.GetString(r.ContentData) == "refresh_token=refresh")), Times.Once());
            settings.AccessToken.Should().Be("new");
            settings.RefreshToken.Should().Be("next");
        }

        [Test]
        public void should_keep_different_subjects_with_the_same_title()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), "{ \"total\": 2, \"limit\": 50, \"offset\": 0, \"data\": [ { \"subject_id\": 39199, \"subject\": { \"id\": 39199, \"name\": \"シリーズタイトル\" } }, { \"subject_id\": 213728, \"subject\": { \"id\": 213728, \"name\": \"シリーズタイトル\" } } ] }"));

            var result = Subject.Fetch();

            result.Series.Select(s => s.ExternalLinks.Single().ExternalId).Should().Equal("39199", "213728");
        }

        [Test]
        public void should_resolve_by_bangumi_id_only()
        {
            Subject.MatchByTitle.Should().BeFalse();
        }

        [Test]
        public void should_start_oauth_through_system_service()
        {
            var result = Subject.RequestAction("startOAuth", new Dictionary<string, string> { { "callbackUrl", "http://localhost/oauth.html" } });

            result.GetType().GetProperty("OauthUrl").GetValue(result).ToString()
                  .Should().StartWith("https://system.ocularr.ink/v1/oauth/bangumi/authorize?");
        }
    }
}
