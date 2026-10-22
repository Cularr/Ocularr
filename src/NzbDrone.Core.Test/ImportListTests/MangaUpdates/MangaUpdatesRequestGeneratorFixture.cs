using System.Linq;
using System.Net.Http;
using System.Text;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.ImportLists.MangaUpdates;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.MangaUpdates
{
    [TestFixture]
    public class MangaUpdatesRequestGeneratorFixture : CoreTest<MangaUpdatesRequestGenerator>
    {
        [SetUp]
        public void Setup()
        {
            Subject.Settings = new MangaUpdatesSettings
            {
                ListType = (int)MangaUpdatesList.Wish
            };
            Subject.SessionToken = "token";
        }

        [Test]
        public void should_search_list_with_bearer_token()
        {
            var request = Subject.GetListItems().GetAllTiers().First().First();

            request.HttpRequest.Method.Should().Be(HttpMethod.Post);
            request.HttpRequest.Url.FullUri.Should().Be("https://api.mangaupdates.com/v1/lists/1/search");
            request.HttpRequest.Headers.Get("Authorization").Should().Be("Bearer token");
            Encoding.UTF8.GetString(request.HttpRequest.ContentData).Should().Contain("\"page\":1").And.Contain("\"perpage\":1000");
        }

        [Test]
        public void should_use_custom_list_id()
        {
            Subject.Settings.CustomListId = 101;

            var request = Subject.GetListItems().GetAllTiers().First().First();

            request.HttpRequest.Url.FullUri.Should().Be("https://api.mangaupdates.com/v1/lists/101/search");
        }

        [Test]
        public void should_fetch_whole_list_in_one_request()
        {
            Subject.GetListItems().GetAllTiers().Single().Should().ContainSingle();
        }
    }
}
