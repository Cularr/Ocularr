using System;
using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.ImportLists.ImportListItems;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests
{
    [TestFixture]
    public class ImportListItemSyncFixture : DbTest<ImportListItemService, ImportListItemInfo>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IImportListItemRepository>(Mocker.Resolve<ImportListItemRepository>());
        }

        private static ImportListItemInfo GivenUnresolvedItem()
        {
            return new ImportListItemInfo
            {
                ImportListId = 1,
                Title = "Unresolved Series",
                ExternalLinks = [new ExternalLink { Name = "AniList", ExternalId = "12345" }]
            };
        }

        [Test]
        public void should_store_external_links()
        {
            Subject.SyncSeriesForList(new List<ImportListItemInfo> { GivenUnresolvedItem() }, 1);

            var stored = Subject.GetAllForLists(new List<int> { 1 });

            stored.Should().ContainSingle();
            stored[0].ExternalLinks.Should().ContainSingle(l => l.Name == "AniList" && l.ExternalId == "12345");
        }

        [Test]
        public void should_not_duplicate_unresolved_item_on_resync()
        {
            Subject.SyncSeriesForList(new List<ImportListItemInfo> { GivenUnresolvedItem() }, 1);
            var removed = Subject.SyncSeriesForList(new List<ImportListItemInfo> { GivenUnresolvedItem() }, 1);

            removed.Should().Be(0);
            Subject.GetAllForLists(new List<int> { 1 }).Should().ContainSingle();
        }

        [Test]
        public void should_store_resolved_baka_id_on_resync()
        {
            Subject.SyncSeriesForList(new List<ImportListItemInfo> { GivenUnresolvedItem() }, 1);

            var resolved = GivenUnresolvedItem();
            resolved.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000099999");
            Subject.SyncSeriesForList(new List<ImportListItemInfo> { resolved }, 1);

            var stored = Subject.GetAllForLists(new List<int> { 1 });

            stored.Should().ContainSingle();
            stored[0].ForeignSeriesId.Should().Be(new Guid("00000000-0000-0000-0000-000000099999"));
            stored[0].ExternalLinks.Should().ContainSingle(l => l.ExternalId == "12345");
        }
    }
}
