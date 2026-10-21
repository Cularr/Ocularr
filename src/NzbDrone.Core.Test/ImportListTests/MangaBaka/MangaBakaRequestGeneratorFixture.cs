using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.ImportLists.MangaBaka;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.MangaBaka
{
    [TestFixture]
    public class MangaBakaRequestGeneratorFixture : CoreTest<MangaBakaRequestGenerator>
    {
        [SetUp]
        public void Setup()
        {
            Subject.Settings = new MangaBakaSettings
            {
                AccessToken = "token",
                ListStatus = (int)MangaBakaStatus.PlanToRead
            };
        }

        [Test]
        public void should_request_library_with_state_and_bearer_token()
        {
            var request = Subject.GetListItems().GetAllTiers().First().First();

            request.HttpRequest.Url.FullUri.Should().Contain("/v1/my/library");
            request.HttpRequest.Url.FullUri.Should().Contain("state=plan_to_read");
            request.HttpRequest.Url.FullUri.Should().Contain("limit=100");
            request.HttpRequest.Url.FullUri.Should().Contain("page=1");
            request.HttpRequest.Headers.Get("Authorization").Should().Be("Bearer token");
        }

        [Test]
        public void should_not_filter_state_for_all()
        {
            Subject.Settings.ListStatus = (int)MangaBakaStatus.All;

            var request = Subject.GetListItems().GetAllTiers().First().First();

            request.HttpRequest.Url.FullUri.Should().NotContain("state=");
        }

        [Test]
        public void should_filter_minimum_rating()
        {
            Subject.Settings.MinimumRating = 70;

            var request = Subject.GetListItems().GetAllTiers().First().First();

            request.HttpRequest.Url.FullUri.Should().Contain("library_rating_lower=70");
        }

        [Test]
        public void should_request_following_pages()
        {
            var pages = Subject.GetListItems().GetAllTiers().First().Take(3).ToList();

            pages.Select(p => p.HttpRequest.Url.FullUri).Should().SatisfyRespectively(
                p => p.Should().Contain("page=1"),
                p => p.Should().Contain("page=2"),
                p => p.Should().Contain("page=3"));
        }
    }
}
