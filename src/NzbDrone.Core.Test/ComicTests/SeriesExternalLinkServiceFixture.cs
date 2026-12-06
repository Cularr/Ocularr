using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ComicTests
{
    [TestFixture]
    public class SeriesExternalLinkServiceFixture : CoreTest<SeriesExternalLinkService>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<ICacheManager>(Mocker.Resolve<CacheManager>());
            Mocker.SetConstant<Lazy<ISeriesService>>(
                new Lazy<ISeriesService>(() => Mocker.GetMock<ISeriesService>().Object));
        }

        private void GivenExternalLinks(params ExternalLink[] links)
        {
            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.All())
                .Returns(links.ToList());
        }

        [Test]
        public void should_return_links_by_series_id()
        {
            GivenExternalLinks(
                new ExternalLink { Id = 1, SeriesId = 1, Name = "MAL", ExternalId = "123" },
                new ExternalLink { Id = 2, SeriesId = 1, Name = "AniList", ExternalId = "456" },
                new ExternalLink { Id = 3, SeriesId = 2, Name = "MAL", ExternalId = "789" });

            var result = Subject.GetBySeriesId(1);

            result.Should().HaveCount(2);
            result.Should().OnlyContain(l => l.SeriesId == 1);
        }

        [Test]
        public void should_return_empty_list_when_no_links_exist()
        {
            GivenExternalLinks();

            var result = Subject.GetBySeriesId(999);

            result.Should().BeEmpty();
        }

        [Test]
        public void should_cache_results_on_second_call()
        {
            GivenExternalLinks(
                new ExternalLink { Id = 1, SeriesId = 1, Name = "MAL", ExternalId = "123" });

            Subject.GetBySeriesId(1);
            Subject.GetBySeriesId(1);

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Verify(r => r.All(), Times.Once());
        }

        [Test]
        public void should_find_link_by_series_id_and_name()
        {
            var expected = new ExternalLink { SeriesId = 1, Name = "AniList", ExternalId = "67890" };

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.FindBySeriesIdAndName(1, "AniList"))
                .Returns(expected);

            var result = Subject.FindBySeriesIdAndName(1, "AniList");

            result.Should().NotBeNull();
            result.ExternalId.Should().Be("67890");
        }

        [Test]
        public void should_return_null_when_link_not_found_by_name()
        {
            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.FindBySeriesIdAndName(1, "Unknown"))
                .Returns((ExternalLink)null);

            var result = Subject.FindBySeriesIdAndName(1, "Unknown");

            result.Should().BeNull();
        }

        [Test]
        public void should_find_series_by_external_id()
        {
            var link = new ExternalLink { SeriesId = 1, Name = "MyAnimeList", ExternalId = "12345" };
            var series = new Series { Id = 1, Title = "Other Series" };

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.FindByExternalId("MyAnimeList", "12345"))
                .Returns(link);

            Mocker.GetMock<ISeriesService>()
                .Setup(s => s.GetSeries(1))
                .Returns(series);

            var result = Subject.FindSeriesByExternalId("MyAnimeList", "12345");

            result.Should().NotBeNull();
            result.Title.Should().Be("Other Series");
        }

        [Test]
        public void should_find_series_by_url()
        {
            var series = new Series { Id = 1, Title = "Other Series" };

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.FindByUrl("https://myanimelist.net/manga/12345"))
                .Returns(new ExternalLink { SeriesId = 1, Name = "MyAnimeList", ExternalId = "12345" });

            Mocker.GetMock<ISeriesService>()
                .Setup(s => s.GetSeries(1))
                .Returns(series);

            Subject.FindSeriesByUrl("https://myanimelist.net/manga/12345").Should().BeSameAs(series);
        }

        [Test]
        public void should_find_series_by_link_id_stored_without_spaces()
        {
            var series = new Series { Id = 1, Title = "Series Title" };

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.FindByExternalId("ComicVine", "49901"))
                .Returns(new ExternalLink { SeriesId = 1, Name = "ComicVine", ExternalId = "49901" });

            Mocker.GetMock<ISeriesService>()
                .Setup(s => s.GetSeries(1))
                .Returns(series);

            Subject.FindSeriesByLink(new ExternalLink { Name = "Comic Vine", ExternalId = "49901" }).Should().BeSameAs(series);
        }

        [Test]
        public void should_find_series_by_link_url()
        {
            var series = new Series { Id = 1, Title = "Series Title" };

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.FindByUrl("https://metron.cloud/series/series-title/"))
                .Returns(new ExternalLink { SeriesId = 1, Url = "https://metron.cloud/series/series-title/" });

            Mocker.GetMock<ISeriesService>()
                .Setup(s => s.GetSeries(1))
                .Returns(series);

            Subject.FindSeriesByLink(new ExternalLink { Url = "https://metron.cloud/series/series-title/" }).Should().BeSameAs(series);
        }

        [Test]
        public void should_not_find_series_for_link_without_id_or_url()
        {
            Subject.FindSeriesByLink(new ExternalLink { Name = "Metron" }).Should().BeNull();
        }

        [Test]
        public void should_return_null_when_external_link_not_found()
        {
            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.FindByExternalId("Unknown", "99999"))
                .Returns((ExternalLink)null);

            var result = Subject.FindSeriesByExternalId("Unknown", "99999");

            result.Should().BeNull();
        }

        [Test]
        public void should_insert_new_links_on_sync()
        {
            var newLinks = new List<ExternalLink>
            {
                new ExternalLink { Id = 0, Name = "MAL", ExternalId = "123" },
                new ExternalLink { Id = 0, Name = "AniList", ExternalId = "456" }
            };

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.GetBySeriesId(1))
                .Returns(new List<ExternalLink>());

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.All())
                .Returns(new List<ExternalLink>());

            Subject.SyncExternalLinksForSeries(1, newLinks);

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Verify(r => r.InsertMany(It.Is<List<ExternalLink>>(l => l.Count == 2 && l.All(x => x.SeriesId == 1))), Times.Once());
        }

        [Test]
        public void should_update_existing_links_on_sync()
        {
            var existingLink = new ExternalLink { Id = 5, SeriesId = 1, Name = "MAL", ExternalId = "123" };
            var updatedLinks = new List<ExternalLink>
            {
                new ExternalLink { Id = 5, Name = "MAL", ExternalId = "123", Url = "https://updated.url" }
            };

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.GetBySeriesId(1))
                .Returns(new List<ExternalLink> { existingLink });

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.All())
                .Returns(new List<ExternalLink>());

            Subject.SyncExternalLinksForSeries(1, updatedLinks);

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Verify(r => r.UpdateMany(It.Is<List<ExternalLink>>(l => l.Count == 1)), Times.Once());
        }

        [Test]
        public void should_delete_removed_links_on_sync()
        {
            var existingLink = new ExternalLink { Id = 5, SeriesId = 1, Name = "MAL", ExternalId = "123" };

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.GetBySeriesId(1))
                .Returns(new List<ExternalLink> { existingLink });

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.All())
                .Returns(new List<ExternalLink>());

            Subject.SyncExternalLinksForSeries(1, new List<ExternalLink>());

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Verify(r => r.DeleteMany(It.Is<List<int>>(ids => ids.Count == 1 && ids[0] == 5)), Times.Once());
        }

        [Test]
        public void should_refresh_cache_after_sync()
        {
            GivenExternalLinks(
                new ExternalLink { Id = 1, SeriesId = 1, Name = "MAL", ExternalId = "old" });

            Subject.GetBySeriesId(1);

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.GetBySeriesId(1))
                .Returns(new List<ExternalLink>());

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.All())
                .Returns(new List<ExternalLink>
                {
                    new ExternalLink { Id = 2, SeriesId = 1, Name = "MAL", ExternalId = "new" }
                });

            Subject.SyncExternalLinksForSeries(1, new List<ExternalLink> { new ExternalLink { Name = "MAL", ExternalId = "new" } });

            var result = Subject.GetBySeriesId(1);

            result.Should().HaveCount(1);
            result[0].ExternalId.Should().Be("new");
        }

        [Test]
        public void should_insert_update_and_delete_in_single_sync()
        {
            var existingLinks = new List<ExternalLink>
            {
                new ExternalLink { Id = 1, SeriesId = 1, Name = "MAL", ExternalId = "111" },
                new ExternalLink { Id = 2, SeriesId = 1, Name = "AniList", ExternalId = "222" }
            };

            var incomingLinks = new List<ExternalLink>
            {
                new ExternalLink { Id = 1, Name = "MAL", ExternalId = "111", Url = "https://updated.url" },
                new ExternalLink { Id = 0, Name = "MangaUpdates", ExternalId = "333" }
            };

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.GetBySeriesId(1))
                .Returns(existingLinks);

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.All())
                .Returns(new List<ExternalLink>());

            Subject.SyncExternalLinksForSeries(1, incomingLinks);

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Verify(r => r.InsertMany(It.Is<List<ExternalLink>>(l => l.Count == 1 && l[0].Name == "MangaUpdates")), Times.Once());

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Verify(r => r.UpdateMany(It.Is<List<ExternalLink>>(l => l.Count == 1 && l[0].Url == "https://updated.url")), Times.Once());

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Verify(r => r.DeleteMany(It.Is<List<int>>(ids => ids.Count == 1 && ids[0] == 2)), Times.Once());
        }

        [Test]
        public void should_not_write_unchanged_links_on_sync()
        {
            var existingLink = new ExternalLink { Id = 5, SeriesId = 1, Name = "MAL", ExternalId = "123", Url = "https://myanimelist.net/manga/123" };

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.GetBySeriesId(1))
                .Returns(new List<ExternalLink> { existingLink });

            Subject.SyncExternalLinksForSeries(1, new List<ExternalLink>
            {
                new ExternalLink { Name = "MAL", ExternalId = "123", Url = "https://myanimelist.net/manga/123" }
            });

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Verify(r => r.InsertMany(It.Is<List<ExternalLink>>(l => l.Count > 0)), Times.Never());
            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Verify(r => r.UpdateMany(It.Is<List<ExternalLink>>(l => l.Count > 0)), Times.Never());
            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Verify(r => r.DeleteMany(It.Is<List<int>>(l => l.Count > 0)), Times.Never());
            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Verify(r => r.All(), Times.Never());
        }

        [Test]
        public void should_delete_links_when_series_deleted()
        {
            var series = new Series { Id = 7 };

            Subject.HandleAsync(new SeriesDeletedEvent(new List<Series> { series }, false, false));

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Verify(r => r.DeleteBySeriesId(7), Times.Once());
        }

        [Test]
        public void should_return_link_by_id()
        {
            var expected = new ExternalLink { Id = 5, SeriesId = 1, Name = "MAL", ExternalId = "123" };

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.Get(5))
                .Returns(expected);

            var result = Subject.GetExternalLink(5);

            result.Should().NotBeNull();
            result.Id.Should().Be(5);
            result.Name.Should().Be("MAL");
        }

        [Test]
        public void should_find_link_by_external_id_directly()
        {
            var expected = new ExternalLink { Id = 3, SeriesId = 1, Name = "AniList", ExternalId = "67890" };

            Mocker.GetMock<ISeriesExternalLinkRepository>()
                .Setup(r => r.FindByExternalId("AniList", "67890"))
                .Returns(expected);

            var result = Subject.FindByExternalId("AniList", "67890");

            result.Should().NotBeNull();
            result.Id.Should().Be(3);
            result.ExternalId.Should().Be("67890");
        }
    }
}
