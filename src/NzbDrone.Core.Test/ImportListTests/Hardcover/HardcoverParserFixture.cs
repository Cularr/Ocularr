using System;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.Exceptions;
using NzbDrone.Core.ImportLists.Hardcover;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.Hardcover
{
    [TestFixture]
    public class HardcoverParserFixture : CoreTest
    {
        private const string Library = @"{ ""data"": { ""me"": [ { ""user_books"": [
            { ""book"": { ""id"": 1, ""title"": ""Series Title, Volume One"", ""slug"": ""series-title-volume-one"", ""release_year"": 2012, ""book_series"": [
                { ""featured"": false, ""series"": { ""id"": 900, ""name"": ""Fourth Series"", ""slug"": ""fourth-series"", ""identifiers"": {} } },
                { ""featured"": true, ""series"": { ""id"": 501, ""name"": ""Series Title"", ""slug"": ""series-title"", ""identifiers"": {} } } ] } },
            { ""book"": { ""id"": 2, ""title"": ""Other Series, Vol. 1"", ""slug"": ""other-series-vol-1"", ""release_year"": 2003, ""book_series"": [
                { ""featured"": true, ""series"": { ""id"": 502, ""name"": ""Other Series (Manga)"", ""slug"": ""other-series"", ""identifiers"": { ""anilist"": [""30002""], ""myanimelist"": 2, ""comicvine"": ""4050-12345"", ""goodreads"": [""1""] } } } ] } },
            { ""book"": { ""id"": 3, ""title"": ""Third Series"", ""slug"": ""third-series"", ""release_year"": 1991, ""book_series"": [] } },
            { ""book"": null }
        ] } ] } }";

        private static ImportListResponse GivenResponse(string content)
        {
            var httpRequest = new HttpRequest("https://api.hardcover.app/v1/graphql");

            return new ImportListResponse(new ImportListRequest(httpRequest), new HttpResponse(httpRequest, new HttpHeader(), content));
        }

        [Test]
        public void should_map_books_to_their_featured_series()
        {
            var parser = new HardcoverParser();

            var items = parser.ParseResponse(GivenResponse(Library));

            items.Select(i => i.Title).Should().Equal("Series Title", "Other Series", "Third Series");
            items.Select(i => i.Year).Should().Equal(0, 0, 1991);
            parser.LastEntryCount.Should().Be(4);
        }

        [Test]
        public void should_link_hardcover_series_and_books()
        {
            var items = new HardcoverParser().ParseResponse(GivenResponse(Library));

            items[0].ExternalLinks.Single().Should().BeEquivalentTo(new { Name = "Hardcover", ExternalId = "501", Url = "https://hardcover.app/series/series-title" });
            items[2].ExternalLinks.Single().Should().BeEquivalentTo(new { Name = "Hardcover", ExternalId = "book-3", Url = "https://hardcover.app/books/third-series" });
        }

        [Test]
        public void should_map_known_identifiers_before_hardcover_link()
        {
            var items = new HardcoverParser().ParseResponse(GivenResponse(Library));

            items[1].ExternalLinks.Select(l => $"{l.Name}:{l.ExternalId}").Should().Equal("AniList:30002", "MyAnimeList:2", "ComicVine:4050-12345", "Hardcover:502");
        }

        [Test]
        public void should_skip_series_returned_on_earlier_pages()
        {
            var parser = new HardcoverParser();

            parser.ParseResponse(GivenResponse(Library));
            var items = parser.ParseResponse(GivenResponse(Library));

            items.Should().BeEmpty();
            parser.LastEntryCount.Should().Be(4);
        }

        [Test]
        public void should_throw_on_graphql_errors()
        {
            Action act = () => new HardcoverParser().ParseResponse(GivenResponse(@"{ ""errors"": [ { ""message"": ""Could not verify JWT: JWTExpired"" } ] }"));

            act.Should().Throw<ImportListException>().WithMessage("*JWTExpired*");
        }

        [Test]
        public void should_return_nothing_for_empty_library()
        {
            var parser = new HardcoverParser();

            parser.ParseResponse(GivenResponse(@"{ ""data"": { ""me"": [ { ""user_books"": [] } ] } }")).Should().BeEmpty();
            parser.LastEntryCount.Should().Be(0);
        }
    }
}
