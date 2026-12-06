using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.AniSearch;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.AniSearch
{
    [TestFixture]
    public class AniSearchParserFixture : CoreTest
    {
        private const string Ratings = @"[
            { ""id-anisearch"": 724, ""id-myanimelist"": 13, ""status"": ""ongoing"", ""personal_rating"": 90 },
            { ""id-anisearch"": 1, ""id-myanimelist"": null, ""status"": ""bookmark"" },
            { ""id-anisearch"": 2, ""id-myanimelist"": 2, ""status"": ""completed"" },
            { ""id-anisearch"": 3, ""id-myanimelist"": 3, ""status"": ""not_interested"" }
        ]";

        private static ImportListResponse GivenResponse(string content)
        {
            var httpRequest = new HttpRequest("https://api.anisearch.com/v1/my/manga/ratings");

            return new ImportListResponse(new ImportListRequest(httpRequest), new HttpResponse(httpRequest, new HttpHeader(), content));
        }

        private static AniSearchParser Parser(AniSearchStatus status)
        {
            return new AniSearchParser(new AniSearchSettings { ListStatus = (int)status });
        }

        [Test]
        public void should_link_entries_to_anisearch_and_myanimelist()
        {
            var items = Parser(AniSearchStatus.All).ParseResponse(GivenResponse(Ratings));

            var firstItem = items.First();
            firstItem.ExternalLinks.Select(l => (l.Name, l.ExternalId)).Should().Equal(("aniSearch", "724"), ("MyAnimeList", "13"));
        }

        [Test]
        public void should_only_link_anisearch_without_myanimelist_id()
        {
            var items = Parser(AniSearchStatus.All).ParseResponse(GivenResponse(Ratings));

            items.Single(i => i.ExternalLinks.First().ExternalId == "1").ExternalLinks.Should().ContainSingle(l => l.Name == "aniSearch");
        }

        [Test]
        public void should_never_import_not_interested_entries()
        {
            var items = Parser(AniSearchStatus.All).ParseResponse(GivenResponse(Ratings));

            items.Select(i => i.ExternalLinks.First().ExternalId).Should().Equal("724", "1", "2");
        }

        [TestCase(AniSearchStatus.Reading, "724")]
        [TestCase(AniSearchStatus.Bookmarked, "1")]
        [TestCase(AniSearchStatus.Completed, "2")]
        public void should_filter_by_status(AniSearchStatus status, string expectedId)
        {
            var items = Parser(status).ParseResponse(GivenResponse(Ratings));

            items.Select(i => i.ExternalLinks.First().ExternalId).Should().Equal(expectedId);
        }
    }
}
