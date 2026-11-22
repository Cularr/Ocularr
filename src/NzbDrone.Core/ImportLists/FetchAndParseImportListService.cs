using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.TPL;
using NzbDrone.Core.Comic;
using NzbDrone.Core.ImportLists.ImportListItems;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.ImportLists
{
    public interface IFetchAndParseImportList
    {
        ImportListFetchResult Fetch();
        ImportListFetchResult FetchSingleList(ImportListDefinition definition);
    }

    public class FetchAndParseImportListService : IFetchAndParseImportList
    {
        private readonly IImportListFactory _importListFactory;
        private readonly IImportListStatusService _importListStatusService;
        private readonly IImportListItemService _importListItemService;
        private readonly IExternalLinkResolver _externalLinkResolver;
        private readonly ISearchForNewSeries _seriesSearchService;
        private readonly Logger _logger;

        public FetchAndParseImportListService(IImportListFactory importListFactory,
            IImportListStatusService importListStatusService,
            IImportListItemService importListItemService,
            IExternalLinkResolver externalLinkResolver,
            ISearchForNewSeries seriesSearchService,
            Logger logger)
        {
            _importListFactory = importListFactory;
            _importListStatusService = importListStatusService;
            _importListItemService = importListItemService;
            _externalLinkResolver = externalLinkResolver;
            _seriesSearchService = seriesSearchService;
            _logger = logger;
        }

        public ImportListFetchResult Fetch()
        {
            var result = new ImportListFetchResult();

            var importLists = _importListFactory.AutomaticAddEnabled();

            if (!importLists.Any())
            {
                _logger.Debug("No enabled import lists, skipping.");
                return result;
            }

            _logger.Debug("Available import lists {0}", importLists.Count);

            var taskList = new List<Task>();
            var taskFactory = new TaskFactory(TaskCreationOptions.LongRunning, TaskContinuationOptions.None);

            foreach (var importList in importLists)
            {
                var importListLocal = importList;
                var importListStatus = _importListStatusService.GetListStatus(importListLocal.Definition.Id).LastInfoSync;

                if (importListStatus.HasValue)
                {
                    var importListNextSync = importListStatus.Value + importListLocal.MinRefreshInterval;

                    if (DateTime.UtcNow < importListNextSync)
                    {
                        _logger.Trace("Skipping refresh of Import List {0} ({1}) due to minimum refresh interval. Next sync after {2}", importList.Name, importListLocal.Definition.Name, importListNextSync);
                        continue;
                    }
                }

                var task = taskFactory.StartNew(() =>
                     {
                         try
                         {
                             var fetchResult = importListLocal.Fetch();
                             var importListReports = fetchResult.Series;

                             if (!fetchResult.AnyFailure)
                             {
                                 ResolveExternalLinks(importListReports, (ImportListDefinition)importListLocal.Definition, importListLocal.MatchByTitle);
                             }

                             lock (result)
                             {
                                 _logger.Debug("Found {0} reports from {1} ({2})", importListReports.Count, importList.Name, importListLocal.Definition.Name);

                                 if (!fetchResult.AnyFailure)
                                 {
                                     importListReports.ForEach(s => s.ImportListId = importList.Definition.Id);
                                     result.Series.AddRange(importListReports);
                                     var removed = _importListItemService.SyncSeriesForList(importListReports, importList.Definition.Id);
                                     _importListStatusService.UpdateListSyncStatus(importList.Definition.Id, removed > 0);
                                 }

                                 result.AnyFailure |= fetchResult.AnyFailure;
                             }
                         }
                         catch (Exception e)
                         {
                             _logger.Error(e, "Error during Import List Sync of {0} ({1})", importList.Name, importListLocal.Definition.Name);
                         }
                     }).LogExceptions();

                taskList.Add(task);
            }

            Task.WaitAll(taskList.ToArray());

            result.Series = result.Series
                .DistinctBy(r => new { r.ForeignSeriesId, r.Title, r.ImportListId })
                .ToList();

            _logger.Debug("Found {0} total reports from {1} lists", result.Series.Count, importLists.Count);

            return result;
        }

        public ImportListFetchResult FetchSingleList(ImportListDefinition definition)
        {
            var result = new ImportListFetchResult();

            var importList = _importListFactory.GetInstance(definition);

            if (importList == null)
            {
                _logger.Debug("Import List {0} ({1}) was not found, skipping.", definition.Id, definition.Name);
                return result;
            }

            if (!definition.EnableAutomaticAdd)
            {
                _logger.Debug("Import List {0} ({1}) is not enabled, skipping.", importList.Name, importList.Definition.Name);
                return result;
            }

            if (!definition.Settings.Validate().IsValid)
            {
                _logger.Warn("Import List {0} ({1}) has invalid settings, skipping.", importList.Name, importList.Definition.Name);
                return result;
            }

            var taskList = new List<Task>();
            var taskFactory = new TaskFactory(TaskCreationOptions.LongRunning, TaskContinuationOptions.None);

            var importListLocal = importList;

            var task = taskFactory.StartNew(() =>
            {
                try
                {
                    var fetchResult = importListLocal.Fetch();
                    var importListReports = fetchResult.Series;

                    if (!fetchResult.AnyFailure)
                    {
                        ResolveExternalLinks(importListReports, (ImportListDefinition)importListLocal.Definition, importListLocal.MatchByTitle);
                    }

                    lock (result)
                    {
                        _logger.Debug("Found {0} reports from {1} ({2})", importListReports.Count, importList.Name, importListLocal.Definition.Name);

                        if (!fetchResult.AnyFailure)
                        {
                            importListReports.ForEach(s => s.ImportListId = importList.Definition.Id);
                            result.Series.AddRange(importListReports);
                            var removed = _importListItemService.SyncSeriesForList(importListReports, importList.Definition.Id);
                            _importListStatusService.UpdateListSyncStatus(importList.Definition.Id, removed > 0);
                        }

                        result.AnyFailure |= fetchResult.AnyFailure;
                    }

                    result.AnyFailure |= fetchResult.AnyFailure;
                }
                catch (Exception e)
                {
                    _logger.Error(e, "Error during Import List Sync of {0} ({1})", importList.Name, importListLocal.Definition.Name);
                }
            }).LogExceptions();

            taskList.Add(task);

            Task.WaitAll(taskList.ToArray());

            return result;
        }

        private void ResolveExternalLinks(List<ImportListItemInfo> items, ImportListDefinition definition, bool matchByTitle)
        {
            var unresolved = items.Where(i => i.ForeignSeriesId == Guid.Empty && i.ExternalLinks is { Count: > 0 }).ToList();

            if (unresolved.Empty())
            {
                return;
            }

            var storedItems = _importListItemService.GetAllForLists(new List<int> { definition.Id });

            foreach (var item in unresolved)
            {
                try
                {
                    ResolveExternalLinks(item, storedItems, definition.Language, matchByTitle);
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "[{0}] Unable to resolve external links", item.Title);
                }
            }
        }

        private void ResolveExternalLinks(ImportListItemInfo item, List<ImportListItemInfo> storedItems, Language language, bool matchByTitle)
        {
            var storedItem = storedItems.FirstOrDefault(s => s.ForeignSeriesId != Guid.Empty &&
                s.ExternalLinks != null &&
                s.ExternalLinks.Any(sl => item.ExternalLinks.Any(l => l.Name == sl.Name && l.ExternalId == sl.ExternalId)));

            if (storedItem != null)
            {
                item.ForeignSeriesId = storedItem.ForeignSeriesId;
                item.Title = storedItem.Title;
                return;
            }

            foreach (var link in item.ExternalLinks)
            {
                var resolvedSeries = _externalLinkResolver.Resolve(link, language);

                if (resolvedSeries != null)
                {
                    item.ForeignSeriesId = resolvedSeries.ForeignSeriesId;
                    item.Title = resolvedSeries.Title;
                    break;
                }
            }

            if (item.ForeignSeriesId == Guid.Empty && matchByTitle)
            {
                var titleSeries = FindSeriesByTitle(item, language);

                if (titleSeries != null)
                {
                    item.ForeignSeriesId = titleSeries.ForeignSeriesId;
                    item.Title = titleSeries.Title;
                }
            }

            if (item.ForeignSeriesId == Guid.Empty)
            {
                _logger.Debug("[{0}] Unable to resolve external links to Gutter ID", item.Title);
            }
        }

        private Series FindSeriesByTitle(ImportListItemInfo item, Language language)
        {
            if (item.Title.IsNullOrWhiteSpace())
            {
                return null;
            }

            var cleanTitle = item.Title.CleanSeriesTitle();
            var matches = _seriesSearchService.SearchForNewSeries(item.Title, language)
                .Where(s => MatchesTitle(s, cleanTitle))
                .ToList();

            return matches.FirstOrDefault(s => item.Year > 0 && s.Year == item.Year) ?? matches.FirstOrDefault();
        }

        private static bool MatchesTitle(Series series, string cleanTitle)
        {
            return (series.Title.IsNotNullOrWhiteSpace() && series.Title.CleanSeriesTitle() == cleanTitle) ||
                   series.CleanOriginalTitle == cleanTitle ||
                   series.Translations?.Any(t => t.CleanTitle == cleanTitle) == true;
        }
    }
}
