using System;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.Kitsu;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ImportListTests.Kitsu
{
    [TestFixture]
    public class KitsuImportFixture : CoreTest<KitsuImport>
    {
        [SetUp]
        public void Setup()
        {
            Subject.Definition = new ImportListDefinition
            {
                Settings = new KitsuSettings
                {
                    Username = "TypNull"
                }
            };
        }

        private static string Url(HttpRequest request) => Uri.UnescapeDataString(request.Url.FullUri);

        private void GivenUser(string users)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.Is<HttpRequest>(r => Url(r).Contains("/users?"))))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), $"{{ \"data\": [{users}] }}"));
        }

        private void GivenPage(int offset, int first, int count, int rating)
        {
            var entries = Enumerable.Range(first, count).Select(i => $"{{ \"id\": \"{i}\", \"type\": \"libraryEntries\", \"attributes\": {{ \"ratingTwenty\": {rating} }}, \"relationships\": {{ \"manga\": {{ \"data\": {{ \"type\": \"manga\", \"id\": \"{i}\" }} }} }} }}");

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.Is<HttpRequest>(r => Url(r).Contains("/library-entries?") && Url(r).Contains($"page[offset]={offset}"))))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), $"{{ \"data\": [{string.Join(",", entries)}] }}"));
        }

        [Test]
        public void should_look_up_user_by_name()
        {
            GivenUser("{ \"id\": \"1772026\", \"type\": \"users\", \"attributes\": { \"name\": \"TypNull\" } }");
            GivenPage(0, 1, 2, 10);

            var result = Subject.Fetch();

            result.Series.Should().HaveCount(2);

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Execute(It.Is<HttpRequest>(r => Url(r).Contains("filter[name]=TypNull"))), Times.Once());
            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Execute(It.Is<HttpRequest>(r => Url(r).Contains("filter[userId]=1772026"))), Times.Once());
        }

        [Test]
        public void should_fail_fetch_for_unknown_user()
        {
            GivenUser(string.Empty);

            var result = Subject.Fetch();

            result.AnyFailure.Should().BeTrue();
            result.Series.Should().BeEmpty();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_fetch_next_page_when_rating_filter_shortens_full_page()
        {
            ((KitsuSettings)Subject.Definition.Settings).MinimumRating = 15;

            GivenUser("{ \"id\": \"1772026\", \"type\": \"users\", \"attributes\": { \"name\": \"TypNull\" } }");
            GivenPage(0, 1, 500, 10);
            GivenPage(500, 501, 1, 20);

            var result = Subject.Fetch();

            result.Series.Select(s => s.ExternalLinks.Single().ExternalId).Should().Equal("501");
        }

        [Test]
        public void should_keep_distinct_series_with_the_same_title()
        {
            GivenUser("{ \"id\": \"1772026\", \"type\": \"users\", \"attributes\": { \"name\": \"TypNull\" } }");

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.Is<HttpRequest>(r => Url(r).Contains("/library-entries?"))))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), "{ \"data\": [ { \"id\": \"1\", \"relationships\": { \"manga\": { \"data\": { \"id\": \"10\" } } } }, { \"id\": \"2\", \"relationships\": { \"manga\": { \"data\": { \"id\": \"11\" } } } } ], \"included\": [ { \"id\": \"10\", \"type\": \"manga\", \"attributes\": { \"canonicalTitle\": \"Same\" } }, { \"id\": \"11\", \"type\": \"manga\", \"attributes\": { \"canonicalTitle\": \"Same\" } } ] }"));

            var result = Subject.Fetch();

            result.Series.Should().HaveCount(2);
        }
    }
}
