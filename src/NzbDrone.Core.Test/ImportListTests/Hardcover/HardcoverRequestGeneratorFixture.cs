using System.Linq;
using System.Net.Http;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using NzbDrone.Core.ImportLists.Hardcover;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.Hardcover
{
    [TestFixture]
    public class HardcoverRequestGeneratorFixture : CoreTest<HardcoverRequestGenerator>
    {
        [SetUp]
        public void Setup()
        {
            Subject.Settings = new HardcoverSettings
            {
                AccessToken = "token",
                ListStatus = (int)HardcoverStatus.WantToRead
            };
        }

        [Test]
        public void should_post_graphql_query_with_bearer_token()
        {
            var request = Subject.GetListItems().GetAllTiers().First().First().HttpRequest;

            request.Method.Should().Be(HttpMethod.Post);
            request.Url.FullUri.Should().Be("https://api.hardcover.app/v1/graphql");
            request.Headers.Get("Authorization").Should().Be("Bearer token");

            var body = JObject.Parse(System.Text.Encoding.UTF8.GetString(request.ContentData));
            body["query"].ToString().Should().Contain("user_books");
            body["variables"]["where"]["status_id"]["_eq"].Value<int>().Should().Be(1);
            body["variables"]["where"]["book"]["book_category_id"]["_eq"].Value<int>().Should().Be(4);
            body["variables"]["limit"].Value<int>().Should().Be(HardcoverRequestGenerator.PageSize);
            body["variables"]["offset"].Value<int>().Should().Be(0);
        }

        [Test]
        public void should_page_by_offset()
        {
            var requests = Subject.GetListItems().GetAllTiers().First().Take(3).ToList();

            requests.Select(r => JObject.Parse(System.Text.Encoding.UTF8.GetString(r.HttpRequest.ContentData))["variables"]["offset"].Value<int>())
                    .Should().Equal(0, HardcoverRequestGenerator.PageSize, 2 * HardcoverRequestGenerator.PageSize);
        }

        [Test]
        public void should_not_filter_status_for_all_or_category_when_disabled()
        {
            Subject.Settings.ListStatus = (int)HardcoverStatus.All;
            Subject.Settings.GraphicNovelsOnly = false;

            var request = Subject.GetListItems().GetAllTiers().First().First().HttpRequest;

            var where = (JObject)JObject.Parse(System.Text.Encoding.UTF8.GetString(request.ContentData))["variables"]["where"];
            where.Properties().Should().BeEmpty();
        }
    }
}
