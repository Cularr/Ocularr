using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.ImportLists.MyAnimeList;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.MyAnimeList
{
    [TestFixture]
    public class MyAnimeListRequestGeneratorFixture : CoreTest<MyAnimeListRequestGenerator>
    {
        [SetUp]
        public void Setup()
        {
            Subject.Settings = new MyAnimeListSettings
            {
                AccessToken = "token",
                ListStatus = (int)MyAnimeListStatus.Reading
            };
        }

        [Test]
        public void should_request_manga_list_with_reading_status()
        {
            var request = Subject.GetListItems().GetAllTiers().First().First();

            request.HttpRequest.Url.FullUri.Should().Contain("/users/@me/mangalist");
            request.HttpRequest.Url.FullUri.Should().Contain("status=reading");
        }

        [Test]
        public void should_not_filter_status_for_all()
        {
            Subject.Settings.ListStatus = (int)MyAnimeListStatus.All;

            var request = Subject.GetListItems().GetAllTiers().First().First();

            request.HttpRequest.Url.FullUri.Should().NotContain("status=");
        }
    }
}
