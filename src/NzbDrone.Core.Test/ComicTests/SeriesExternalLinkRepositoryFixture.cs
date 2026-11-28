using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ComicTests
{
    [TestFixture]
    public class SeriesExternalLinkRepositoryFixture : DbTest<SeriesExternalLinkRepository, ExternalLink>
    {
        [SetUp]
        public void Setup()
        {
            var links = new List<ExternalLink>
            {
                new ExternalLink { SeriesId = 1, Name = "MyAnimeList", ExternalId = "12345", Url = "https://myanimelist.net/manga/12345" },
                new ExternalLink { SeriesId = 1, Name = "AniList", ExternalId = "67890", Url = "https://anilist.co/manga/67890" },
                new ExternalLink { SeriesId = 1, Name = "MangaUpdates", ExternalId = "11111", Url = "https://mangaupdates.com/series/11111" },
                new ExternalLink { SeriesId = 2, Name = "MyAnimeList", ExternalId = "99999", Url = "https://myanimelist.net/manga/99999" },
                new ExternalLink { SeriesId = 2, Name = "AniList", ExternalId = "88888", Url = "https://anilist.co/manga/88888" }
            };

            Db.InsertMany(links);
        }

        [Test]
        public void should_store_link_without_url()
        {
            Subject.Insert(new ExternalLink { SeriesId = 3, Name = "OpenTome", ExternalId = "abc-1" });

            Subject.GetBySeriesId(3).Should().ContainSingle().Which.Url.Should().BeNull();
        }

        [Test]
        public void should_get_links_by_series_id()
        {
            var result = Subject.GetBySeriesId(1);

            result.Should().HaveCount(3);
            result.Should().OnlyContain(l => l.SeriesId == 1);
        }

        [Test]
        public void should_return_empty_list_for_unknown_series()
        {
            var result = Subject.GetBySeriesId(999);

            result.Should().BeEmpty();
        }

        [Test]
        public void should_find_by_series_id_and_name()
        {
            var result = Subject.FindBySeriesIdAndName(1, "AniList");

            result.Should().NotBeNull();
            result.ExternalId.Should().Be("67890");
        }

        [Test]
        public void should_find_by_url()
        {
            var result = Subject.FindByUrl("https://anilist.co/manga/67890");

            result.Should().NotBeNull();
            result.SeriesId.Should().Be(1);
        }

        [Test]
        public void should_return_null_for_unknown_url()
        {
            Subject.FindByUrl("https://anilist.co/manga/1").Should().BeNull();
        }

        [Test]
        public void should_return_null_when_name_not_found()
        {
            var result = Subject.FindBySeriesIdAndName(1, "Unknown");

            result.Should().BeNull();
        }

        [Test]
        public void should_find_by_external_id()
        {
            var result = Subject.FindByExternalId("MyAnimeList", "12345");

            result.Should().NotBeNull();
            result.SeriesId.Should().Be(1);
        }

        [Test]
        public void should_delete_all_links_for_series()
        {
            Subject.DeleteBySeriesId(1);

            Subject.GetBySeriesId(1).Should().BeEmpty();
            Subject.GetBySeriesId(2).Should().HaveCount(2);
        }

        [Test]
        public void should_return_null_when_external_id_not_found()
        {
            var result = Subject.FindByExternalId("MyAnimeList", "nonexistent");

            result.Should().BeNull();
        }
    }
}
