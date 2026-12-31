using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using FluentAssertions;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using NzbDrone.Common.Cloud;
using NzbDrone.Common.Http;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.Hardcover;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ImportListTests.Hardcover
{
    [TestFixture]
    public class HardcoverImportFixture : CoreTest<HardcoverImport>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IOcularrCloudRequestBuilder>(new OcularrCloudRequestBuilder());

            Subject.Definition = new ImportListDefinition
            {
                Settings = new HardcoverSettings
                {
                    AccessToken = "access",
                    RefreshToken = "refresh",
                    Expires = DateTime.UtcNow.AddDays(1)
                }
            };
        }

        private static int Offset(HttpRequest request)
        {
            return JObject.Parse(Encoding.UTF8.GetString(request.ContentData))["variables"]["offset"].Value<int>();
        }

        private void GivenPage(int offset, int first, int count, int seriesId = 0)
        {
            var books = Enumerable.Range(first, count).Select(i => $"{{ \"book\": {{ \"id\": {i}, \"title\": \"Book {i}\", \"slug\": \"book-{i}\", \"release_year\": 2020, \"book_series\": [ {{ \"featured\": true, \"series\": {{ \"id\": {(seriesId > 0 ? seriesId : i)}, \"name\": \"Series {i}\", \"slug\": \"series-{i}\", \"identifiers\": {{}} }} }} ] }} }}");

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.Is<HttpRequest>(r => r.Url.FullUri.EndsWith("/graphql") && Offset(r) == offset)))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), $"{{ \"data\": {{ \"me\": [ {{ \"user_books\": [{string.Join(",", books)}] }} ] }} }}"));
        }

        [Test]
        public void should_start_oauth_through_system_service()
        {
            var callbackUrl = "http://localhost:8989/oauth.html";

            var result = Subject.RequestAction("startOAuth", new Dictionary<string, string> { { "callbackUrl", callbackUrl } });

            result.GetType().GetProperty("OauthUrl").GetValue(result).Should()
                  .Be($"https://system.ocularr.ink/v1/oauth/hardcover/authorize?state={Uri.EscapeDataString(callbackUrl)}");
        }

        [Test]
        public void should_renew_expiring_token_through_system_service()
        {
            ((HardcoverSettings)Subject.Definition.Settings).Expires = DateTime.UtcNow.AddMinutes(1);

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Post<ImportListAuthToken>(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse<ImportListAuthToken>(new HttpResponse(r, new HttpHeader(), "{ \"access_token\": \"new\", \"expires_in\": 604800, \"refresh_token\": \"next\" }")));

            GivenPage(0, 1, 0);

            Subject.Fetch();

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Post<ImportListAuthToken>(It.Is<HttpRequest>(r => r.Url.FullUri == "https://system.ocularr.ink/v1/oauth/hardcover/renew" && r.Headers.ContentType == "application/x-www-form-urlencoded" && r.ContentSummary == null && Encoding.UTF8.GetString(r.ContentData) == "refresh_token=refresh")), Times.Once());
            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Execute(It.Is<HttpRequest>(r => r.Headers.Get("Authorization") == "Bearer new")), Times.Once());
        }

        [Test]
        public void should_fail_fetch_when_token_renewal_cannot_connect()
        {
            ((HardcoverSettings)Subject.Definition.Settings).Expires = DateTime.UtcNow.AddMinutes(1);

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
            ((HardcoverSettings)Subject.Definition.Settings).Expires = DateTime.UtcNow.AddMinutes(1);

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
        public void should_stop_after_short_page()
        {
            GivenPage(0, 1, 100);
            GivenPage(100, 101, 5);

            var result = Subject.Fetch();

            result.Series.Should().HaveCount(105);

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Execute(It.Is<HttpRequest>(r => Offset(r) == 200)), Times.Never());
        }

        [Test]
        public void should_fetch_next_page_when_books_of_one_series_fill_a_page()
        {
            GivenPage(0, 1, 100, seriesId: 7);
            GivenPage(100, 101, 1);

            var result = Subject.Fetch();

            result.Series.Select(s => s.ExternalLinks.Single().ExternalId).Should().Equal("7", "101");
        }

        [Test]
        public void should_remove_series_repeated_across_pages()
        {
            GivenPage(0, 1, 100, seriesId: 7);
            GivenPage(100, 101, 1, seriesId: 7);

            var result = Subject.Fetch();

            result.Series.Should().ContainSingle().Which.ExternalLinks.Single().ExternalId.Should().Be("7");
        }

        [Test]
        public void should_fetch_series_after_a_thousand_books_of_one_series()
        {
            for (var page = 0; page < 10; page++)
            {
                GivenPage(page * 100, (page * 100) + 1, 100, seriesId: 7);
            }

            GivenPage(1000, 1001, 1);

            var result = Subject.Fetch();

            result.Series.Select(s => s.ExternalLinks.Single().ExternalId).Should().Equal("7", "1001");
        }

        [Test]
        public void should_fail_fetch_for_rejected_token()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => throw new HttpException(new HttpResponse(r, new HttpHeader(), "{ \"error\": \"Unable to verify token\" }", HttpStatusCode.Unauthorized)));

            var result = Subject.Fetch();

            result.AnyFailure.Should().BeTrue();
            result.Series.Should().BeEmpty();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_match_by_title()
        {
            Subject.MatchByTitle.Should().BeTrue();
        }
    }
}
