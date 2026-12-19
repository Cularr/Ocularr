using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.ImportLists.Exclusions;
using NzbDrone.Core.ImportLists.ImportListItems;
using NzbDrone.Core.Jobs;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.ThingiProvider.Events;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.ImportLists
{
    public class ImportListSyncService : IExecute<ImportListSyncCommand>, IHandleAsync<ProviderDeletedEvent<IImportList>>
    {
        private readonly IImportListFactory _importListFactory;
        private readonly IImportListStatusService _importListStatusService;
        private readonly IImportListExclusionService _importListExclusionService;
        private readonly IImportListItemService _importListItemService;
        private readonly IFetchAndParseImportList _listFetcherAndParser;
        private readonly ISeriesService _seriesService;
        private readonly IAddSeriesService _addSeriesService;
        private readonly IConfigService _configService;
        private readonly ITaskManager _taskManager;
        private readonly IEditionMonitoredService _editionMonitoredService;
        private readonly Logger _logger;

        public ImportListSyncService(IImportListFactory importListFactory,
                              IImportListStatusService importListStatusService,
                              IImportListExclusionService importListExclusionService,
                              IImportListItemService importListItemService,
                              IFetchAndParseImportList listFetcherAndParser,
                              ISeriesService seriesService,
                              IAddSeriesService addSeriesService,
                              IConfigService configService,
                              ITaskManager taskManager,
                              IEditionMonitoredService editionMonitoredService,
                              Logger logger)
        {
            _importListFactory = importListFactory;
            _importListStatusService = importListStatusService;
            _importListExclusionService = importListExclusionService;
            _importListItemService = importListItemService;
            _listFetcherAndParser = listFetcherAndParser;
            _seriesService = seriesService;
            _addSeriesService = addSeriesService;
            _configService = configService;
            _taskManager = taskManager;
            _editionMonitoredService = editionMonitoredService;
            _logger = logger;
        }

        private bool AllListsSuccessfulWithAPendingClean()
        {
            var lists = _importListFactory.AutomaticAddEnabled(false);
            var anyRemoved = false;

            foreach (var list in lists)
            {
                var status = _importListStatusService.GetListStatus(list.Definition.Id);

                if (status.DisabledTill.HasValue)
                {
                    // list failed the last time it was synced.
                    return false;
                }

                if (!status.LastInfoSync.HasValue)
                {
                    // list has never been synced.
                    return false;
                }

                anyRemoved |= status.HasRemovedItemSinceLastClean;
            }

            return anyRemoved;
        }

        private void SyncAll()
        {
            if (_importListFactory.AutomaticAddEnabled().Empty())
            {
                _logger.Debug("No import lists with automatic add enabled");

                return;
            }

            _logger.ProgressInfo("Starting Import List Sync");

            var result = _listFetcherAndParser.Fetch();

            var listItems = result.Series.ToList();

            ProcessListItems(listItems);

            RemoveTagsFromSeriesNotOnLists();

            TryCleanLibrary();
        }

        private void SyncList(ImportListDefinition definition)
        {
            _logger.ProgressInfo("Starting Import List Refresh for List {0}", definition.Name);

            var result = _listFetcherAndParser.FetchSingleList(definition);

            var listItems = result.Series.ToList();

            ProcessListItems(listItems);

            RemoveTagsFromSeriesNotOnLists();

            TryCleanLibrary();
        }

        private void ProcessListItems(List<ImportListItemInfo> items)
        {
            var seriesToAdd = new List<Series>();

            if (items.Count == 0)
            {
                _logger.ProgressInfo("No list items to process");

                return;
            }

            _logger.ProgressInfo("Processing {0} list items", items.Count);

            var reportNumber = 1;

            var excludedForeignSeriesIds = _importListExclusionService.All().Select(e => e.ForeignSeriesId).ToHashSet();
            var importLists = _importListFactory.All();

            var existingSeriesIds = _seriesService.AllSeriesForeignSeriesIds().ToDictionary(x => x.Value, x => x.Key);
            var pendingSeriesByForeignSeriesId = new Dictionary<Guid, Series>();

            var existingSeriesToUpdate = new Dictionary<int, HashSet<int>>();

            foreach (var item in items)
            {
                _logger.ProgressTrace("Processing list item {0}/{1}", reportNumber, items.Count);

                reportNumber++;

                var importList = importLists.Single(x => x.Id == item.ImportListId);

                if (!importList.EnableAutomaticAdd)
                {
                    continue;
                }

                if (item.ForeignSeriesId == Guid.Empty)
                {
                    _logger.Debug("[{0}] Rejected, unable to find Gutter ID", item.Title);
                    continue;
                }

                // Check to see if series excluded
                if (excludedForeignSeriesIds.Contains(item.ForeignSeriesId))
                {
                    _logger.Debug("{0} [{1}] Rejected due to list exclusion", item.ForeignSeriesId, item.Title);
                    continue;
                }

                // Break if Series Exists in DB, if it exists, update the tags with the tags in the import list and move to the next item
                if (existingSeriesIds.TryGetValue(item.ForeignSeriesId, out var existingSeriesId))
                {
                    QueueTagsOnPendingSeries(importList, existingSeriesToUpdate, existingSeriesId);

                    _logger.Debug("{0} [{1}] Rejected, series exists in database", item.ForeignSeriesId, item.Title);
                    continue;
                }

                // Append Series if not already in DB or already on add list
                if (!pendingSeriesByForeignSeriesId.TryGetValue(item.ForeignSeriesId, out var pendingSeries))
                {
                    pendingSeries = new Series
                    {
                        ForeignSeriesId = item.ForeignSeriesId,
                        Title = item.Title,
                        Year = item.Year,
                        MonitorNewItems = importList.MonitorNewItems,
                        RootFolderPath = importList.RootFolderPath,
                        QualityProfileId = importList.QualityProfileId,
                        EditionProfileId = importList.EditionProfileId,
                        Language = importList.Language,
                        VolumeFolder = importList.VolumeFolder,
                        Tags = new HashSet<int>(importList.Tags),
                        AddOptions = new AddSeriesOptions
                        {
                            SearchForMissingChapters = importList.SearchForMissingChapters,
                            Monitor = importList.ShouldMonitor
                        }
                    };

                    pendingSeriesByForeignSeriesId.Add(item.ForeignSeriesId, pendingSeries);
                    seriesToAdd.Add(pendingSeries);
                }
                else
                {
                    // Add the tags for the current import list to the existing queued series.
                    foreach (var tag in importList.Tags)
                    {
                        pendingSeries.Tags.Add(tag);
                    }
                }
            }

            _addSeriesService.AddSeries(seriesToAdd, true);
            UpdateTagsOnPendingSeries(existingSeriesToUpdate);

            _logger.ProgressInfo("Import List Sync Completed. Items found: {0}, Series added: {1}", items.Count, seriesToAdd.Count);
        }

        private void QueueTagsOnPendingSeries(ImportListDefinition importList, Dictionary<int, HashSet<int>> existingSeriesToUpdate, int existingSeriesId)
        {
            if (importList.TagExisting == TagExistingType.None || importList.Tags.Count == 0)
            {
                return;
            }

            if (existingSeriesToUpdate.TryGetValue(existingSeriesId, out var tagsToAdd))
            {
                foreach (var importListTag in importList.Tags)
                {
                    tagsToAdd.Add(importListTag);
                }
            }
            else
            {
                existingSeriesToUpdate.Add(existingSeriesId, new HashSet<int>(importList.Tags));
            }
        }

        private void UpdateTagsOnPendingSeries(Dictionary<int, HashSet<int>> existingSeriesToUpdate)
        {
            if (existingSeriesToUpdate.Count == 0)
            {
                return;
            }

            var possibleSeriesToUpdate = _seriesService.GetSeries(existingSeriesToUpdate.Keys);
            var seriesWithUpdatedTags = new List<Series>();

            foreach (var series in possibleSeriesToUpdate)
            {
                var tags = existingSeriesToUpdate[series.Id];
                var currentTagsCount = series.Tags.Count;

                foreach (var tag in tags)
                {
                    series.Tags.Add(tag);
                }

                if (currentTagsCount != series.Tags.Count)
                {
                    _logger.Debug("{0} [{1}] tagged existing series", series.ForeignSeriesId, series.Title);
                    seriesWithUpdatedTags.Add(series);
                }
            }

            _seriesService.UpdateTags(seriesWithUpdatedTags);
        }

        private void RemoveTagsFromSeriesNotOnLists()
        {
            var importLists = _importListFactory.All().Where(l => l.EnableAutomaticAdd).ToList();

            var tagsToSync = importLists
                .Where(l => l.TagExisting == TagExistingType.Sync)
                .SelectMany(l => l.Tags)
                .ToHashSet();

            if (tagsToSync.Empty())
            {
                return;
            }

            var listsByTag = tagsToSync.ToDictionary(t => t, t => importLists.Where(l => l.Tags.Contains(t)).ToList());

            tagsToSync.RemoveWhere(tag =>
            {
                var unsyncedList = listsByTag[tag].FirstOrDefault(l => !HasSyncedSuccessfully(l.Id));

                if (unsyncedList != null)
                {
                    _logger.Debug("Not removing tag {0}, import list {1} has not synced successfully", tag, unsyncedList.Name);
                    return true;
                }

                return false;
            });

            if (tagsToSync.Empty())
            {
                return;
            }

            var itemsByList = _importListItemService.GetAllForLists(importLists.Select(l => l.Id).ToList())
                .GroupBy(i => i.ImportListId)
                .ToDictionary(g => g.Key, g => new ListItemIds(g));

            var seriesWithUpdatedTags = new List<Series>();

            foreach (var series in _seriesService.GetAllSeries())
            {
                var tagsToRemove = series.Tags
                    .Where(tag => tagsToSync.Contains(tag) &&
                                  !listsByTag[tag].Any(l => itemsByList.TryGetValue(l.Id, out var items) && items.Contains(series)))
                    .ToList();

                if (tagsToRemove.Empty())
                {
                    continue;
                }

                series.Tags.ExceptWith(tagsToRemove);

                _logger.Debug("{0} [{1}] no longer on import lists, removed tags", series.ForeignSeriesId, series.Title);
                seriesWithUpdatedTags.Add(series);
            }

            _seriesService.UpdateTags(seriesWithUpdatedTags);
        }

        private bool HasSyncedSuccessfully(int importListId)
        {
            var status = _importListStatusService.GetListStatus(importListId);

            return !status.DisabledTill.HasValue && status.LastInfoSync.HasValue;
        }

        private class ListItemIds
        {
            private readonly HashSet<Guid> _foreignSeriesIds;

            public ListItemIds(IEnumerable<ImportListItemInfo> listItems)
            {
                _foreignSeriesIds = listItems.Where(l => l.ForeignSeriesId != Guid.Empty).Select(l => l.ForeignSeriesId).ToHashSet();
            }

            public bool Contains(Series series)
            {
                return _foreignSeriesIds.Contains(series.ForeignSeriesId);
            }
        }

        public void Execute(ImportListSyncCommand message)
        {
            if (message.DefinitionId.HasValue)
            {
                SyncList(_importListFactory.Get(message.DefinitionId.Value));
            }
            else
            {
                SyncAll();
            }
        }

        private void TryCleanLibrary()
        {
            if (_configService.ListSyncLevel == ListSyncLevelType.Disabled)
            {
                return;
            }

            if (AllListsSuccessfulWithAPendingClean())
            {
                CleanLibrary();
            }
        }

        private void CleanLibrary()
        {
            if (_configService.ListSyncLevel == ListSyncLevelType.Disabled)
            {
                return;
            }

            var seriesToUpdate = new List<Series>();
            var seriesInLibrary = _seriesService.GetAllSeries();
            var allListItems = new ListItemIds(_importListItemService.All());

            foreach (var series in seriesInLibrary)
            {
                if (!allListItems.Contains(series))
                {
                    switch (_configService.ListSyncLevel)
                    {
                        case ListSyncLevelType.LogOnly:
                            _logger.Info("{0} was in your library, but not found in your lists --> You might want to unmonitor or remove it", series);
                            break;
                        case ListSyncLevelType.KeepAndUnmonitor when series.IsSelectedEditionMonitored():
                            _logger.Info("{0} was in your library, but not found in your lists --> Keeping in library but unmonitoring it", series);
                            _editionMonitoredService.SetSelectedEditionMonitored(series, false);
                            seriesToUpdate.Add(series);
                            break;
                        case ListSyncLevelType.KeepAndTag when !series.Tags.Contains(_configService.ListSyncTag):
                            _logger.Info("{0} was in your library, but not found in your lists --> Keeping in library but tagging it", series);
                            series.Tags.Add(_configService.ListSyncTag);
                            seriesToUpdate.Add(series);
                            break;
                        default:
                            break;
                    }
                }
            }

            _seriesService.UpdateSeries(seriesToUpdate, false);
            _importListStatusService.MarkListsAsCleaned();
        }

        public void HandleAsync(ProviderDeletedEvent<IImportList> message)
        {
            TryCleanLibrary();
        }
    }
}
