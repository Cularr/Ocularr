using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.ImportListItems;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests
{
    public abstract class FetchAndParseImportListFixtureBase : CoreTest<FetchAndParseImportListService>
    {
        protected List<IImportList> _importLists;
        protected List<ImportListItemInfo> _listSeries;

        [SetUp]
        public void Setup()
        {
            _importLists = new List<IImportList>();

            Mocker.GetMock<IImportListFactory>()
                  .Setup(v => v.AutomaticAddEnabled(It.IsAny<bool>()))
                  .Returns(_importLists);

            _listSeries = Builder<ImportListItemInfo>.CreateListOfSize(5)
                .Build().ToList();

            Mocker.GetMock<IImportListItemService>()
                  .Setup(v => v.GetAllForLists(It.IsAny<List<int>>()))
                  .Returns(new List<ImportListItemInfo>());

            Mocker.SetConstant<IExternalLinkResolver>(Mocker.Resolve<ExternalLinkResolver>());
        }

        protected Mock<IImportList> WithList(int id, bool enabled, bool enabledAuto, ImportListFetchResult fetchResult, TimeSpan? minRefresh = null, int? lastSyncOffset = null, int? syncDeletedCount = null)
        {
            return CreateListResult(id, enabled, enabledAuto, fetchResult, minRefresh, lastSyncOffset, syncDeletedCount);
        }

        protected Mock<IImportList> CreateListResult(int id, bool enabled, bool enabledAuto, ImportListFetchResult fetchResult, TimeSpan? minRefresh = null, int? lastSyncOffset = null, int? syncDeletedCount = null)
        {
            var refreshInterval = minRefresh ?? TimeSpan.FromHours(12);
            var importListDefinition = new ImportListDefinition { Id = id, Enable = enabled, EnableAutomaticAdd = enabledAuto, MinRefreshInterval = refreshInterval };

            var mockImportList = new Mock<IImportList>();
            mockImportList.SetupGet(s => s.Definition).Returns(importListDefinition);
            mockImportList.Setup(s => s.Fetch()).Returns(fetchResult);
            mockImportList.SetupGet(s => s.MinRefreshInterval).Returns(refreshInterval);

            DateTime? lastSync = lastSyncOffset.HasValue ? DateTime.UtcNow.AddHours(lastSyncOffset.Value) : null;
            Mocker.GetMock<IImportListStatusService>()
                .Setup(v => v.GetListStatus(id))
                .Returns(new ImportListStatus() { LastInfoSync = lastSync });

            if (syncDeletedCount.HasValue)
            {
                Mocker.GetMock<IImportListItemService>()
                    .Setup(v => v.SyncSeriesForList(It.IsAny<List<ImportListItemInfo>>(), id))
                    .Returns(syncDeletedCount.Value);
            }

            _importLists.Add(mockImportList.Object);

            return mockImportList;
        }
    }
}
