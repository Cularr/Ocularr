using System;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.ImportLists.Kitsu;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.Kitsu
{
    [TestFixture]
    public class KitsuRequestGeneratorFixture : CoreTest<KitsuRequestGenerator>
    {
        [SetUp]
        public void Setup()
        {
            Subject.Settings = new KitsuSettings
            {
                Username = "TypNull",
                ListStatus = (int)KitsuStatus.Completed
            };
            Subject.UserId = "1772026";
        }

        private string FirstUrl()
        {
            return Uri.UnescapeDataString(Subject.GetListItems().GetAllTiers().First().First().HttpRequest.Url.FullUri);
        }

        [Test]
        public void should_request_manga_library_of_user()
        {
            var url = FirstUrl();

            url.Should().StartWith("https://kitsu.app/api/edge/library-entries?");
            url.Should().Contain("filter[userId]=1772026");
            url.Should().Contain("filter[kind]=manga");
            url.Should().Contain("filter[status]=completed");
            url.Should().Contain("include=manga");
            url.Should().Contain("page[limit]=500");
            url.Should().Contain("page[offset]=0");
        }

        [Test]
        public void should_not_filter_status_for_all()
        {
            Subject.Settings.ListStatus = (int)KitsuStatus.All;

            FirstUrl().Should().NotContain("filter[status]");
        }

        [Test]
        public void should_request_following_pages()
        {
            var urls = Subject.GetListItems().GetAllTiers().First().Select(r => Uri.UnescapeDataString(r.HttpRequest.Url.FullUri)).ToList();

            urls.Should().HaveCount(2);
            urls[1].Should().Contain("page[offset]=500");
        }
    }
}
