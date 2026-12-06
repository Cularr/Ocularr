using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.Metron;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.Metron
{
    [TestFixture]
    public class MetronParserFixture : CoreTest
    {
        private const string PullList = @"{
            ""count"": 3,
            ""next"": null,
            ""previous"": null,
            ""results"": [
                { ""id"": 1, ""series"": { ""id"": 8477, ""series"": ""Series Title (2024)"", ""year_began"": 2024, ""year_end"": null, ""volume"": 1, ""modified"": ""2026-10-25T22:40:43-04:00"" }, ""added_on"": ""2026-10-24T13:47:37-04:00"" },
                { ""id"": 2, ""series"": { ""id"": 2185, ""series"": ""Other Series (2012)"", ""year_began"": 2012, ""year_end"": null, ""volume"": 1, ""modified"": ""2026-10-01T10:00:00-04:00"" }, ""added_on"": ""2026-10-24T13:48:00-04:00"" },
                { ""id"": 3, ""series"": null, ""added_on"": ""2026-10-24T13:49:00-04:00"" }
            ]
        }";

        private const string Collection = @"{
            ""count"": 4,
            ""next"": null,
            ""previous"": null,
            ""results"": [
                { ""id"": 10, ""issue"": { ""id"": 100, ""series"": { ""id"": 8477, ""name"": ""Series Title"", ""volume"": 1, ""year_began"": 2024 }, ""number"": ""1"", ""cover_date"": ""2024-12-01"" }, ""quantity"": 1 },
                { ""id"": 11, ""issue"": { ""id"": 101, ""series"": { ""id"": 8477, ""name"": ""Series Title"", ""volume"": 1, ""year_began"": 2024 }, ""number"": ""2"", ""cover_date"": ""2025-01-01"" }, ""quantity"": 1 },
                { ""id"": 12, ""issue"": { ""id"": 102, ""series"": { ""id"": 2185, ""name"": ""Other Series"", ""volume"": 1, ""year_began"": 2012 }, ""number"": ""1"", ""cover_date"": ""2012-03-01"" }, ""quantity"": 1 },
                { ""id"": 13, ""issue"": null, ""quantity"": 1 }
            ]
        }";

        private const string WeeklyReleases = @"{
            ""count"": 4,
            ""next"": null,
            ""previous"": null,
            ""results"": [
                { ""id"": 151337, ""series"": { ""id"": 8477, ""name"": ""Series Title"", ""volume"": 1, ""year_began"": 2024 }, ""number"": ""13"", ""issue"": ""Series Title (2024) #13"", ""cover_date"": ""2026-01-01"", ""store_date"": ""2025-11-19"", ""image"": null, ""cover_hash"": """", ""modified"": ""2025-11-19T08:00:00-05:00"" },
                { ""id"": 151338, ""series"": { ""id"": 8477, ""name"": ""Series Title"", ""volume"": 1, ""year_began"": 2024 }, ""number"": ""13"", ""issue"": ""Series Title (2024) #13"", ""cover_date"": ""2026-01-01"", ""store_date"": ""2025-11-19"", ""image"": null, ""cover_hash"": """", ""modified"": ""2025-11-19T08:00:00-05:00"" },
                { ""id"": 151400, ""series"": { ""id"": 2185, ""name"": ""Other Series"", ""volume"": 1, ""year_began"": 2012 }, ""number"": ""73"", ""issue"": ""Other Series (2012) #73"", ""cover_date"": ""2025-11-01"", ""store_date"": ""2025-11-19"", ""image"": null, ""cover_hash"": """", ""modified"": ""2025-11-19T08:00:00-05:00"" },
                { ""id"": 151401, ""series"": null, ""number"": ""1"", ""issue"": """", ""cover_date"": null, ""store_date"": ""2025-11-19"", ""image"": null, ""cover_hash"": """", ""modified"": ""2025-11-19T08:00:00-05:00"" }
            ]
        }";

        private static ImportListResponse GivenResponse(string content)
        {
            var httpRequest = new HttpRequest("https://metron.cloud/api/pull_list/series/");

            return new ImportListResponse(new ImportListRequest(httpRequest), new HttpResponse(httpRequest, new HttpHeader(), content));
        }

        [Test]
        public void should_map_pull_list_series_to_metron_links()
        {
            var parser = new MetronParser(new MetronSettings { ListType = (int)MetronListType.PullList });

            var items = parser.ParseResponse(GivenResponse(PullList));

            items.Select(i => i.Title).Should().Equal("Series Title (2024)", "Other Series (2012)");
            items.Select(i => i.Year).Should().Equal(2024, 2012);
            items.Select(i => i.ExternalLinks.Single().Name).Should().AllBe("Metron");
            items.Select(i => i.ExternalLinks.Single().ExternalId).Should().Equal("8477", "2185");
            parser.HasNextPage.Should().BeFalse();
        }

        [Test]
        public void should_map_collection_issues_to_their_series_once()
        {
            var parser = new MetronParser(new MetronSettings { ListType = (int)MetronListType.Collection });

            var items = parser.ParseResponse(GivenResponse(Collection));

            items.Select(i => i.Title).Should().Equal("Series Title", "Other Series");
            items.Select(i => i.Year).Should().Equal(2024, 2012);
            items.Select(i => i.ExternalLinks.Single().ExternalId).Should().Equal("8477", "2185");
            parser.HasNextPage.Should().BeFalse();
        }

        [Test]
        public void should_map_weekly_releases_to_their_series_once()
        {
            var parser = new MetronParser(new MetronSettings { ListType = (int)MetronListType.WeeklyReleases });

            var items = parser.ParseResponse(GivenResponse(WeeklyReleases));

            items.Select(i => i.Title).Should().Equal("Series Title", "Other Series");
            items.Select(i => i.Year).Should().Equal(2024, 2012);
            items.Select(i => i.ExternalLinks.Single().ExternalId).Should().Equal("8477", "2185");
            parser.HasNextPage.Should().BeFalse();
        }

        [Test]
        public void should_report_next_page()
        {
            var parser = new MetronParser(new MetronSettings { ListType = (int)MetronListType.PullList });

            parser.ParseResponse(GivenResponse(PullList.Replace(@"""next"": null", @"""next"": ""https://metron.cloud/api/pull_list/series/?page=2""")));

            parser.HasNextPage.Should().BeTrue();
        }

        [Test]
        public void should_return_nothing_for_empty_list()
        {
            new MetronParser(new MetronSettings()).ParseResponse(GivenResponse(@"{ ""count"": 0, ""next"": null, ""previous"": null, ""results"": [] }")).Should().BeEmpty();
        }
    }
}
