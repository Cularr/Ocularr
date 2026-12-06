using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.MangaUpdates;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.MangaUpdates
{
    [TestFixture]
    public class MangaUpdatesParserFixture : CoreTest
    {
        private const string List = @"{
            ""total_hits"": 3, ""page"": 1, ""per_page"": 100,
            ""results"": [
                { ""record"": { ""series"": { ""id"": 55099564912, ""title"": ""Series Title"" }, ""list_id"": 0 }, ""metadata"": { ""user_rating"": 9 } },
                { ""record"": { ""series"": { ""id"": 60085561294, ""title"": ""Other Series"" }, ""list_id"": 0 }, ""metadata"": { ""user_rating"": null } },
                { ""record"": { ""series"": { ""id"": 35, ""title"": ""Small"" }, ""list_id"": 0 }, ""metadata"": { ""user_rating"": 4 } }
            ]
        }";

        private static ImportListResponse GivenResponse(string content)
        {
            var httpRequest = new HttpRequest("https://api.mangaupdates.com/v1/lists/0/search");

            return new ImportListResponse(new ImportListRequest(httpRequest), new HttpResponse(httpRequest, new HttpHeader(), content));
        }

        [Test]
        public void should_map_series_ids_to_base36_mangaupdates_links()
        {
            var items = new MangaUpdatesParser(new MangaUpdatesSettings()).ParseResponse(GivenResponse(List));

            items.Select(i => i.Title).Should().Equal("Series Title", "Other Series", "Small");
            items.Select(i => i.ExternalLinks.Single().Name).Should().AllBe("MangaUpdates");
            items.Select(i => i.ExternalLinks.Single().ExternalId).Should().Equal("pb8uwds", "rlpe3ta", "z");
        }

        [Test]
        public void should_skip_series_below_minimum_rating()
        {
            var items = new MangaUpdatesParser(new MangaUpdatesSettings { MinimumRating = 5 }).ParseResponse(GivenResponse(List));

            items.Select(i => i.ExternalLinks.Single().ExternalId).Should().Equal("pb8uwds");
        }

        [Test]
        public void should_return_nothing_for_empty_list()
        {
            new MangaUpdatesParser(new MangaUpdatesSettings()).ParseResponse(GivenResponse(@"{ ""total_hits"": 0, ""results"": [] }")).Should().BeEmpty();
        }
    }
}
