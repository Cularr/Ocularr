using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.ImportLists.ImportListItems;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests
{
    public class ImportListItemServiceFixture : CoreTest<ImportListItemService>
    {
        private void GivenExisting(List<ImportListItemInfo> existing)
        {
            Mocker.GetMock<IImportListItemRepository>()
                .Setup(v => v.GetAllForLists(It.IsAny<List<int>>()))
                .Returns(existing);
        }

        [Test]
        public void should_insert_new_update_existing_and_delete_missing_based_on_baka_id()
        {
            var existing = Builder<ImportListItemInfo>.CreateListOfSize(2)
                .All()
                .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000000"))
                .TheFirst(1)
                .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000006"))
                .TheNext(1)
                .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000007"))
                .Build().ToList();

            var newItem = Builder<ImportListItemInfo>.CreateNew()
                .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000005"))
                .Build();

            var updatedItem = Builder<ImportListItemInfo>.CreateNew()
                .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000006"))
                .Build();

            GivenExisting(existing);
            var newItems = new List<ImportListItemInfo> { newItem, updatedItem };

            var numDeleted = Subject.SyncSeriesForList(newItems, 1);

            numDeleted.Should().Be(1);

            Mocker.GetMock<IImportListItemRepository>()
                .Verify(v => v.InsertMany(It.Is<List<ImportListItemInfo>>(s => s.Count == 1 && s[0].ForeignSeriesId == newItem.ForeignSeriesId)), Times.Once());

            Mocker.GetMock<IImportListItemRepository>()
                .Verify(v => v.UpdateMany(It.Is<List<ImportListItemInfo>>(s => s.Count == 1 && s[0].ForeignSeriesId == updatedItem.ForeignSeriesId)), Times.Once());

            Mocker.GetMock<IImportListItemRepository>()
                .Verify(v => v.DeleteMany(It.Is<List<ImportListItemInfo>>(s => s.Count == 1 && s[0].ForeignSeriesId != newItem.ForeignSeriesId && s[0].ForeignSeriesId != updatedItem.ForeignSeriesId)), Times.Once());
        }

        [Test]
        public void should_insert_new_update_existing_and_delete_missing_based_on_imdb_id()
        {
            var existing = Builder<ImportListItemInfo>.CreateListOfSize(2)
                .All()
                .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000000"))
                .With(s => s.ExternalLinks = new List<ExternalLink>())
                .TheFirst(1)
                .With(s => s.ExternalLinks = new List<ExternalLink> { new ExternalLink { Name = "IMDb", ExternalId = "6" } })
                .TheNext(1)
                .With(s => s.ExternalLinks = new List<ExternalLink> { new ExternalLink { Name = "IMDb", ExternalId = "7" } })
                .Build().ToList();

            var newItem = Builder<ImportListItemInfo>.CreateNew()
                .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000000"))
                .With(s => s.ExternalLinks = new List<ExternalLink> { new ExternalLink { Name = "IMDb", ExternalId = "5" } })
                .Build();

            var updatedItem = Builder<ImportListItemInfo>.CreateNew()
                .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000000"))
                .With(s => s.ExternalLinks = new List<ExternalLink> { new ExternalLink { Name = "IMDb", ExternalId = "6" } })
                .Build();

            GivenExisting(existing);
            var newItems = new List<ImportListItemInfo> { newItem, updatedItem };

            var numDeleted = Subject.SyncSeriesForList(newItems, 1);

            numDeleted.Should().Be(1);

            Mocker.GetMock<IImportListItemRepository>()
                .Verify(v => v.InsertMany(It.Is<List<ImportListItemInfo>>(s => s.Count == 1 && s[0].ExternalLinks.Any(l => l.Name == "IMDb" && l.ExternalId == "5"))), Times.Once());

            Mocker.GetMock<IImportListItemRepository>()
                .Verify(v => v.UpdateMany(It.Is<List<ImportListItemInfo>>(s => s.Count == 1 && s[0].ExternalLinks.Any(l => l.Name == "IMDb" && l.ExternalId == "6"))), Times.Once());

            Mocker.GetMock<IImportListItemRepository>()
                .Verify(v => v.DeleteMany(It.Is<List<ImportListItemInfo>>(s => s.Count == 1 && s[0].ExternalLinks.Any(l => l.ExternalId == "7"))), Times.Once());
        }

        [Test]
        public void should_insert_new_update_existing_and_delete_missing_based_on_tmdb_id()
        {
            var existing = Builder<ImportListItemInfo>.CreateListOfSize(2)
                .All()
                .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000000"))
                .With(s => s.ExternalLinks = new List<ExternalLink>())
                .TheFirst(1)
                .With(s => s.ExternalLinks = new List<ExternalLink> { new ExternalLink { Name = "MyAnimeList", ExternalId = "6" } })
                .TheNext(1)
                .With(s => s.ExternalLinks = new List<ExternalLink> { new ExternalLink { Name = "MyAnimeList", ExternalId = "7" } })
                .Build().ToList();

            var newItem = Builder<ImportListItemInfo>.CreateNew()
                .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000000"))
                .With(s => s.ExternalLinks = new List<ExternalLink> { new ExternalLink { Name = "MyAnimeList", ExternalId = "5" } })
                .Build();

            var updatedItem = Builder<ImportListItemInfo>.CreateNew()
                .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000000"))
                .With(s => s.ExternalLinks = new List<ExternalLink> { new ExternalLink { Name = "MyAnimeList", ExternalId = "6" } })
                .Build();

            GivenExisting(existing);
            var newItems = new List<ImportListItemInfo> { newItem, updatedItem };

            var numDeleted = Subject.SyncSeriesForList(newItems, 1);

            numDeleted.Should().Be(1);

            Mocker.GetMock<IImportListItemRepository>()
                .Verify(v => v.InsertMany(It.Is<List<ImportListItemInfo>>(s => s.Count == 1 && s[0].ExternalLinks.Any(l => l.Name == "MyAnimeList" && l.ExternalId == "5"))), Times.Once());

            Mocker.GetMock<IImportListItemRepository>()
                .Verify(v => v.UpdateMany(It.Is<List<ImportListItemInfo>>(s => s.Count == 1 && s[0].ExternalLinks.Any(l => l.Name == "MyAnimeList" && l.ExternalId == "6"))), Times.Once());

            Mocker.GetMock<IImportListItemRepository>()
                .Verify(v => v.DeleteMany(It.Is<List<ImportListItemInfo>>(s => s.Count == 1 && s[0].ExternalLinks.Any(l => l.ExternalId == "7"))), Times.Once());
        }

        [Test]
        public void should_insert_new_update_existing_and_delete_missing_based_on_mal_id()
        {
            var existing = Builder<ImportListItemInfo>.CreateListOfSize(2)
                .All()
                .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000000"))
                .With(s => s.ExternalLinks = new List<ExternalLink>())
                .TheFirst(1)
                .With(s => s.ExternalLinks = new List<ExternalLink> { new ExternalLink { Name = "MyAnimeList", ExternalId = "6" } })
                .TheNext(1)
                .With(s => s.ExternalLinks = new List<ExternalLink> { new ExternalLink { Name = "MyAnimeList", ExternalId = "7" } })
                .Build().ToList();

            var newItem = Builder<ImportListItemInfo>.CreateNew()
                .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000000"))
                .With(s => s.ExternalLinks = new List<ExternalLink> { new ExternalLink { Name = "MyAnimeList", ExternalId = "5" } })
                .Build();

            var updatedItem = Builder<ImportListItemInfo>.CreateNew()
                .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000000"))
                .With(s => s.ExternalLinks = new List<ExternalLink> { new ExternalLink { Name = "MyAnimeList", ExternalId = "6" } })
                .Build();

            GivenExisting(existing);
            var newItems = new List<ImportListItemInfo> { newItem, updatedItem };

            var numDeleted = Subject.SyncSeriesForList(newItems, 1);

            numDeleted.Should().Be(1);

            Mocker.GetMock<IImportListItemRepository>()
                .Verify(v => v.InsertMany(It.Is<List<ImportListItemInfo>>(s => s.Count == 1 && s[0].ExternalLinks.Any(l => l.Name == "MyAnimeList" && l.ExternalId == "5"))), Times.Once());

            Mocker.GetMock<IImportListItemRepository>()
                .Verify(v => v.UpdateMany(It.Is<List<ImportListItemInfo>>(s => s.Count == 1 && s[0].ExternalLinks.Any(l => l.Name == "MyAnimeList" && l.ExternalId == "6"))), Times.Once());

            Mocker.GetMock<IImportListItemRepository>()
                .Verify(v => v.DeleteMany(It.Is<List<ImportListItemInfo>>(s => s.Count == 1 && s[0].ExternalLinks.Any(l => l.ExternalId == "7"))), Times.Once());
        }

        [Test]
        public void should_insert_new_update_existing_and_delete_missing_based_on_anilist_id()
        {
            var existing = Builder<ImportListItemInfo>.CreateListOfSize(2)
                .All()
                .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000000"))
                .With(s => s.ExternalLinks = new List<ExternalLink>())
                .TheFirst(1)
                .With(s => s.ExternalLinks = new List<ExternalLink> { new ExternalLink { Name = "AniList", ExternalId = "6" } })
                .TheNext(1)
                .With(s => s.ExternalLinks = new List<ExternalLink> { new ExternalLink { Name = "AniList", ExternalId = "7" } })
                .Build().ToList();

            var newItem = Builder<ImportListItemInfo>.CreateNew()
                .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000000"))
                .With(s => s.ExternalLinks = new List<ExternalLink> { new ExternalLink { Name = "AniList", ExternalId = "5" } })
                .Build();

            var updatedItem = Builder<ImportListItemInfo>.CreateNew()
                .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000000"))
                .With(s => s.ExternalLinks = new List<ExternalLink> { new ExternalLink { Name = "AniList", ExternalId = "6" } })
                .Build();

            GivenExisting(existing);
            var newItems = new List<ImportListItemInfo> { newItem, updatedItem };

            var numDeleted = Subject.SyncSeriesForList(newItems, 1);

            numDeleted.Should().Be(1);

            Mocker.GetMock<IImportListItemRepository>()
                .Verify(v => v.InsertMany(It.Is<List<ImportListItemInfo>>(s => s.Count == 1 && s[0].ExternalLinks.Any(l => l.Name == "AniList" && l.ExternalId == "5"))), Times.Once());

            Mocker.GetMock<IImportListItemRepository>()
                .Verify(v => v.UpdateMany(It.Is<List<ImportListItemInfo>>(s => s.Count == 1 && s[0].ExternalLinks.Any(l => l.Name == "AniList" && l.ExternalId == "6"))), Times.Once());

            Mocker.GetMock<IImportListItemRepository>()
                .Verify(v => v.DeleteMany(It.Is<List<ImportListItemInfo>>(s => s.Count == 1 && s[0].ExternalLinks.Any(l => l.ExternalId == "7"))), Times.Once());
        }
    }
}
