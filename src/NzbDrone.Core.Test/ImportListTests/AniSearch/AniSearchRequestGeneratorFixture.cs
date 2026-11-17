using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.ImportLists.AniSearch;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.AniSearch
{
    [TestFixture]
    public class AniSearchRequestGeneratorFixture : CoreTest<AniSearchRequestGenerator>
    {
        [SetUp]
        public void Setup()
        {
            Subject.Settings = new AniSearchSettings
            {
                AccessToken = "token"
            };
        }

        [Test]
        public void should_request_manga_ratings_of_the_signed_in_user()
        {
            var request = Subject.GetListItems().GetAllTiers().First().First();

            request.HttpRequest.Url.FullUri.Should().Be("https://api.anisearch.com/v1/my/manga/ratings");
            request.HttpRequest.Headers.GetSingleValue("Authorization").Should().Be("Bearer token");
        }
    }
}
