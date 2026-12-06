using System;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.ImportLists.Metron;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.Metron
{
    [TestFixture]
    public class MetronRequestGeneratorFixture : CoreTest<MetronRequestGenerator>
    {
        [SetUp]
        public void Setup()
        {
            Subject.Settings = new MetronSettings
            {
                ApiToken = "secret",
                ListType = (int)MetronListType.PullList
            };
        }

        [Test]
        public void should_request_pull_list_series_with_bearer_token()
        {
            var request = Subject.GetListItems().GetAllTiers().First().First().HttpRequest;

            request.Url.FullUri.Should().Be("https://metron.cloud/api/pull_list/series/?page=1");
            request.Headers.GetSingleValue("Authorization").Should().Be("Bearer secret");
        }

        [Test]
        public void should_request_collection()
        {
            Subject.Settings.ListType = (int)MetronListType.Collection;

            Subject.GetListItems().GetAllTiers().First().First().HttpRequest.Url.FullUri.Should().Be("https://metron.cloud/api/collection/?page=1");
        }

        [Test]
        public void should_request_following_pages()
        {
            var urls = Subject.GetListItems().GetAllTiers().First().Select(r => r.HttpRequest.Url.FullUri).ToList();

            urls.Should().HaveCount(MetronRequestGenerator.MaxPages);
            urls[1].Should().EndWith("?page=2");
        }

        private static string CurrentWeek()
        {
            var today = DateTime.UtcNow.Date;
            var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));

            return $"store_date_range_after={monday:yyyy-MM-dd}&store_date_range_before={monday.AddDays(6):yyyy-MM-dd}";
        }

        [Test]
        public void should_request_issues_released_this_week()
        {
            Subject.Settings.ListType = (int)MetronListType.WeeklyReleases;

            var request = Subject.GetListItems().GetAllTiers().First().First().HttpRequest;

            request.Url.FullUri.Should().Be($"https://metron.cloud/api/issue/?{CurrentWeek()}&page=1");
            request.Headers.GetSingleValue("Authorization").Should().Be("Bearer secret");
        }

        [Test]
        public void should_request_weekly_releases_per_publisher()
        {
            Subject.Settings.ListType = (int)MetronListType.WeeklyReleases;
            Subject.Settings.Publishers = new[] { "APRICOT Comics", " Carpet " };

            var chains = Subject.GetListItems().GetAllTiers().ToList();

            chains.Select(c => c.First().HttpRequest.Url.FullUri).Should().Equal(
                $"https://metron.cloud/api/issue/?{CurrentWeek()}&publisher_name=APRICOT%20Comics&page=1",
                $"https://metron.cloud/api/issue/?{CurrentWeek()}&publisher_name=Carpet&page=1");
            chains.First().Skip(1).First().HttpRequest.Url.FullUri.Should().EndWith("&page=2");
        }

        [Test]
        public void should_ignore_publishers_for_other_list_types()
        {
            Subject.Settings.Publishers = new[] { "APRICOT Comics" };

            Subject.GetListItems().GetAllTiers().Single().First().HttpRequest.Url.FullUri.Should().Be("https://metron.cloud/api/pull_list/series/?page=1");
        }

        [Test]
        public void should_use_custom_base_url()
        {
            Subject.Settings.BaseUrl = "https://metron.example.org/api/";

            Subject.GetListItems().GetAllTiers().First().First().HttpRequest.Url.FullUri.Should().Be("https://metron.example.org/api/pull_list/series/?page=1");
        }
    }
}
