using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.ImportLists.Bangumi;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.Bangumi
{
    [TestFixture]
    public class BangumiRequestGeneratorFixture : CoreTest<BangumiRequestGenerator>
    {
        [SetUp]
        public void Setup()
        {
            Subject.Settings = new BangumiSettings
            {
                Username = "sai",
                ListStatus = (int)BangumiStatus.Doing
            };
        }

        [Test]
        public void should_request_book_collections_of_user_with_status()
        {
            var request = Subject.GetListItems().GetAllTiers().First().First();

            request.HttpRequest.Url.FullUri.Should().StartWith("https://api.bgm.tv/v0/users/sai/collections?");
            request.HttpRequest.Url.FullUri.Should().Contain("subject_type=1");
            request.HttpRequest.Url.FullUri.Should().MatchRegex("[?&]type=3(&|$)");
            request.HttpRequest.Url.FullUri.Should().Contain("limit=50");
            request.HttpRequest.Url.FullUri.Should().Contain("offset=0");
            request.HttpRequest.Headers.Get("Authorization").Should().BeNull();
        }

        [Test]
        public void should_not_filter_status_for_all()
        {
            Subject.Settings.ListStatus = (int)BangumiStatus.All;

            var request = Subject.GetListItems().GetAllTiers().First().First();

            request.HttpRequest.Url.FullUri.Should().NotMatchRegex("[?&]type=");
        }

        [Test]
        public void should_send_token_when_signed_in()
        {
            Subject.Settings.AccessToken = "token";

            var request = Subject.GetListItems().GetAllTiers().First().First();

            request.HttpRequest.Headers.Get("Authorization").Should().Be("Bearer token");
        }

        [Test]
        public void should_page_by_offset_up_to_one_thousand_entries()
        {
            var pages = Subject.GetListItems().GetAllTiers().First().ToList();

            pages.Should().HaveCount(20);
            pages.First().HttpRequest.Url.FullUri.Should().Contain("offset=0");
            pages[1].HttpRequest.Url.FullUri.Should().Contain("offset=50");
            pages.Last().HttpRequest.Url.FullUri.Should().Contain("offset=950");
        }

        [Test]
        public void should_request_books_of_index()
        {
            Subject.Settings = new BangumiSettings { ListType = (int)BangumiListType.Index, IndexId = 2 };

            var pages = Subject.GetListItems().GetAllTiers().First().ToList();

            pages.Should().HaveCount(20);
            pages[0].HttpRequest.Url.FullUri.Should().Be("https://api.bgm.tv/v0/indices/2/subjects?type=1&limit=50&offset=0");
            pages[19].HttpRequest.Url.FullUri.Should().Be("https://api.bgm.tv/v0/indices/2/subjects?type=1&limit=50&offset=950");
        }

        [Test]
        public void should_require_username_only_for_collections()
        {
            new BangumiSettings().Validate().Errors.Should().Contain(e => e.PropertyName == "Username");
            new BangumiSettings { ListType = (int)BangumiListType.Index, IndexId = 2 }.Validate().IsValid.Should().BeTrue();
        }

        [Test]
        public void should_require_index_id_for_index()
        {
            new BangumiSettings { ListType = (int)BangumiListType.Index }.Validate().Errors.Should().Contain(e => e.PropertyName == "IndexId");
            new BangumiSettings { Username = "sai" }.Validate().IsValid.Should().BeTrue();
        }
    }
}
