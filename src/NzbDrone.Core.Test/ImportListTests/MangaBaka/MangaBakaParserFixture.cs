using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.MangaBaka;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.MangaBaka
{
    [TestFixture]
    public class MangaBakaParserFixture : CoreTest
    {
        private const string Library = @"{
            ""status"": 200,
            ""pagination"": { ""count"": 2, ""page"": 1, ""limit"": 100, ""next"": null, ""previous"": null },
            ""data"": [
                { ""series_id"": 377, ""state"": ""reading"", ""rating"": 90, ""Series"": { ""id"": 377, ""title"": ""SERIES TITLE"" }, ""Entries"": [] },
                { ""series_id"": 1, ""state"": ""plan_to_read"", ""rating"": null }
            ]
        }";

        private static ImportListResponse GivenResponse(string content)
        {
            var httpRequest = new HttpRequest("https://api.mangabaka.org/v1/my/library");

            return new ImportListResponse(new ImportListRequest(httpRequest), new HttpResponse(httpRequest, new HttpHeader(), content));
        }

        [Test]
        public void should_map_library_entries_to_mangabaka_links()
        {
            var items = new MangaBakaParser().ParseResponse(GivenResponse(Library));

            items.Should().HaveCount(2);
            items[0].Title.Should().Be("SERIES TITLE");
            items.Select(i => i.ExternalLinks.Single().Name).Should().AllBe("MangaBaka");
            items.Select(i => i.ExternalLinks.Single().ExternalId).Should().Equal("377", "1");
        }

        [Test]
        public void should_return_nothing_for_empty_library()
        {
            new MangaBakaParser().ParseResponse(GivenResponse(@"{ ""status"": 200, ""data"": [] }")).Should().BeEmpty();
        }
    }
}
