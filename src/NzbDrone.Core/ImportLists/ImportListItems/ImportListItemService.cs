using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.ThingiProvider.Events;

namespace NzbDrone.Core.ImportLists.ImportListItems
{
    public interface IImportListItemService
    {
        List<ImportListItemInfo> All();
        List<ImportListItemInfo> GetAllForLists(List<int> listIds);
        int SyncSeriesForList(List<ImportListItemInfo> listSeries, int listId);
    }

    public class ImportListItemService : IImportListItemService, IHandleAsync<ProviderDeletedEvent<IImportList>>
    {
        private readonly IImportListItemRepository _importListItemRepository;

        public ImportListItemService(IImportListItemRepository importListItemRepository)
        {
            _importListItemRepository = importListItemRepository;
        }

        public int SyncSeriesForList(List<ImportListItemInfo> listSeries, int listId)
        {
            var existingListSeries = GetAllForLists(new List<int> { listId });

            var toAdd = new List<ImportListItemInfo>();
            var toUpdate = new List<ImportListItemInfo>();

            listSeries.ForEach(item =>
            {
                var existingItem = FindItem(existingListSeries, item);

                if (existingItem == null)
                {
                    toAdd.Add(item);
                    return;
                }

                // Remove so we'll only be left with items to remove at the end
                existingListSeries.Remove(existingItem);
                toUpdate.Add(existingItem);

                existingItem.Title = item.Title;
                existingItem.Year = item.Year;
                existingItem.ForeignSeriesId = item.ForeignSeriesId;
                existingItem.ExternalLinks = item.ExternalLinks;
                existingItem.ReleaseDate = item.ReleaseDate;
            });

            _importListItemRepository.InsertMany(toAdd);
            _importListItemRepository.UpdateMany(toUpdate);
            _importListItemRepository.DeleteMany(existingListSeries);

            return existingListSeries.Count;
        }

        public List<ImportListItemInfo> All()
        {
            return _importListItemRepository.All().ToList();
        }

        public List<ImportListItemInfo> GetAllForLists(List<int> listIds)
        {
            return _importListItemRepository.GetAllForLists(listIds).ToList();
        }

        public void HandleAsync(ProviderDeletedEvent<IImportList> message)
        {
            var seriesOnList = _importListItemRepository.GetAllForLists(new List<int> { message.ProviderId });
            _importListItemRepository.DeleteMany(seriesOnList);
        }

        private ImportListItemInfo FindItem(List<ImportListItemInfo> existingItems, ImportListItemInfo item)
        {
            return existingItems.FirstOrDefault(e =>
            {
                if (e.ForeignSeriesId != Guid.Empty && item.ForeignSeriesId != Guid.Empty && e.ForeignSeriesId == item.ForeignSeriesId)
                {
                    return true;
                }

                if (item.ExternalLinks != null && item.ExternalLinks.Count > 0 &&
                    e.ExternalLinks != null && e.ExternalLinks.Count > 0)
                {
                    foreach (var link in item.ExternalLinks)
                    {
                        if (e.ExternalLinks.Any(el => el.Name == link.Name && el.ExternalId == link.ExternalId))
                        {
                            return true;
                        }
                    }
                }

                return false;
            });
        }
    }
}
