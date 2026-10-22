using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.Kitsu;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.Kitsu
{
    [TestFixture]
    public class KitsuParserFixture : CoreTest
    {
        private const string Library = @"{
            ""data"": [
                { ""id"": ""1"", ""type"": ""libraryEntries"", ""attributes"": { ""status"": ""completed"", ""ratingTwenty"": 14 }, ""relationships"": { ""manga"": { ""data"": { ""type"": ""manga"", ""id"": ""19682"" } } } },
                { ""id"": ""2"", ""type"": ""libraryEntries"", ""attributes"": { ""status"": ""completed"", ""ratingTwenty"": null }, ""relationships"": { ""manga"": { ""data"": { ""type"": ""manga"", ""id"": ""14916"" } } } },
                { ""id"": ""3"", ""type"": ""libraryEntries"", ""attributes"": { ""status"": ""completed"", ""ratingTwenty"": 20 }, ""relationships"": { ""manga"": { ""data"": { ""type"": ""manga"", ""id"": ""24147"" } } } }
            ],
            ""included"": [
                { ""id"": ""19682"", ""type"": ""manga"", ""attributes"": { ""canonicalTitle"": ""Ansatsu Kyoushitsu"" } },
                { ""id"": ""14916"", ""type"": ""manga"", ""attributes"": { ""canonicalTitle"": ""Attack on Titan"" } },
                { ""id"": ""24147"", ""type"": ""manga"", ""attributes"": { ""canonicalTitle"": ""One Punch-Man"" } }
            ],
            ""meta"": { ""count"": 3 },
            ""links"": { ""first"": ""f"", ""last"": ""l"" }
        }";

        private static ImportListResponse GivenResponse(string content)
        {
            var httpRequest = new HttpRequest("https://kitsu.app/api/edge/library-entries");

            return new ImportListResponse(new ImportListRequest(httpRequest), new HttpResponse(httpRequest, new HttpHeader(), content));
        }

        [Test]
        public void should_map_entries_to_kitsu_links()
        {
            var items = new KitsuParser(new KitsuSettings()).ParseResponse(GivenResponse(Library));

            items.Select(i => i.Title).Should().Equal("Ansatsu Kyoushitsu", "Attack on Titan", "One Punch-Man");
            items.Select(i => i.ExternalLinks.Single().Name).Should().AllBe("Kitsu");
            items.Select(i => i.ExternalLinks.Single().ExternalId).Should().Equal("19682", "14916", "24147");
        }

        [Test]
        public void should_skip_entries_below_minimum_rating_but_count_them()
        {
            var parser = new KitsuParser(new KitsuSettings { MinimumRating = 15 });

            var items = parser.ParseResponse(GivenResponse(Library));

            items.Select(i => i.ExternalLinks.Single().ExternalId).Should().Equal("24147");
            parser.LastEntryCount.Should().Be(3);
        }

        [Test]
        public void should_return_nothing_for_empty_library()
        {
            new KitsuParser(new KitsuSettings()).ParseResponse(GivenResponse(@"{ ""data"": [], ""meta"": { ""count"": 0 } }")).Should().BeEmpty();
        }
    }
}
