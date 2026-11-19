using System;
using System.Text;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cloud;
using NzbDrone.Common.Http;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.MyAnimeList;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.MyAnimeList
{
    [TestFixture]
    public class MyAnimeListImportFixture : CoreTest<MyAnimeListImport>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IOcularrCloudRequestBuilder>(new OcularrCloudRequestBuilder());

            Subject.Definition = new ImportListDefinition
            {
                Settings = new MyAnimeListSettings
                {
                    AccessToken = "access",
                    RefreshToken = "refresh",
                    Expires = DateTime.UtcNow.AddDays(-1)
                }
            };
        }

        [Test]
        public void should_renew_expired_token_through_system_service()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Post<MyAnimeListAuthToken>(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse<MyAnimeListAuthToken>(new HttpResponse(r, new HttpHeader(), "{ \"access_token\": \"new\", \"expires_in\": 3600, \"refresh_token\": \"next\" }")));

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), "{ \"data\": [], \"paging\": {} }"));

            Subject.Fetch();

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Post<MyAnimeListAuthToken>(It.Is<HttpRequest>(r => r.Url.FullUri == "https://system.ocularr.ink/v1/oauth/myanimelist/renew" && r.Headers.ContentType == "application/x-www-form-urlencoded" && r.ContentSummary == null && Encoding.UTF8.GetString(r.ContentData) == "refresh_token=refresh")), Times.Once());
        }
    }
}
