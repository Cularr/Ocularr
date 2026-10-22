using System.Net;
using System.Net.Http;
using System.Text;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.MangaUpdates;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ImportListTests.MangaUpdates
{
    [TestFixture]
    public class MangaUpdatesImportFixture : CoreTest<MangaUpdatesImport>
    {
        [SetUp]
        public void Setup()
        {
            Subject.Definition = new ImportListDefinition
            {
                Settings = new MangaUpdatesSettings
                {
                    Username = "user",
                    Password = "pass"
                }
            };
        }

        private void GivenLogin()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.Is<HttpRequest>(r => r.Method == HttpMethod.Put)))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), "{ \"status\": \"success\", \"reason\": \"Successfully logged in.\", \"context\": { \"session_token\": \"session\", \"uid\": 1 } }"));
        }

        private void GivenList(string results)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.Is<HttpRequest>(r => r.Method == HttpMethod.Post)))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), $"{{ \"total_hits\": 0, \"page\": 1, \"per_page\": 100, \"results\": [{results}] }}"));
        }

        [Test]
        public void should_log_in_and_use_session_token()
        {
            GivenLogin();
            GivenList(string.Empty);

            Subject.Fetch();

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Execute(It.Is<HttpRequest>(r => r.Method == HttpMethod.Put && r.Url.FullUri == "https://api.mangaupdates.com/v1/account/login" && Encoding.UTF8.GetString(r.ContentData).Contains("\"username\":\"user\""))), Times.Once());

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Execute(It.Is<HttpRequest>(r => r.Method == HttpMethod.Post && r.Headers.Get("Authorization") == "Bearer session")), Times.Once());
        }

        [Test]
        public void should_fail_fetch_when_login_fails()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.Is<HttpRequest>(r => r.Method == HttpMethod.Put)))
                  .Returns<HttpRequest>(r => throw new HttpException(r, new HttpResponse(r, new HttpHeader(), "{ \"status\": \"exception\", \"reason\": \"Invalid credentials.\" }", HttpStatusCode.Unauthorized)));

            var result = Subject.Fetch();

            result.AnyFailure.Should().BeTrue();
            result.Series.Should().BeEmpty();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_keep_distinct_series_with_the_same_title()
        {
            GivenLogin();
            GivenList("{ \"record\": { \"series\": { \"id\": 10, \"title\": \"Same\" } } }, { \"record\": { \"series\": { \"id\": 11, \"title\": \"Same\" } } }, { \"record\": { \"series\": { \"id\": 10, \"title\": \"Same\" } } }");

            var result = Subject.Fetch();

            result.Series.Should().HaveCount(2);
        }

        [Test]
        public void should_fetch_whole_list_once_when_filtering_by_rating()
        {
            ((MangaUpdatesSettings)Subject.Definition.Settings).MinimumRating = 5;

            GivenLogin();
            GivenList("{ \"record\": { \"series\": { \"id\": 10, \"title\": \"Low\" } }, \"metadata\": { \"user_rating\": 3 } }, { \"record\": { \"series\": { \"id\": 11, \"title\": \"High\" } }, \"metadata\": { \"user_rating\": 9 } }");

            var result = Subject.Fetch();

            result.Series.Should().ContainSingle().Which.Title.Should().Be("High");

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Execute(It.Is<HttpRequest>(r => r.Method == HttpMethod.Post)), Times.Once());
        }
    }
}
