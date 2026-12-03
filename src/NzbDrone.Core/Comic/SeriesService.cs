using System;
using System.Collections.Generic;
using System.Linq;
using FluentValidation;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.AutoTagging;
using NzbDrone.Core.Comic.Commands;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Validation.Paths;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Comic
{
    public interface ISeriesService
    {
        Series GetSeries(int seriesId);
        List<Series> GetSeries(IEnumerable<int> seriesIds);
        List<Series> FindSeries(IEnumerable<int> seriesIds);
        Series AddSeries(Series newSeries);
        List<Series> AddSeries(List<Series> newSeries);
        Series FindByForeignSeriesId(Guid foreignSeriesId);
        List<Series> FindAllByTitle(string title);
        List<Series> FindAllByTitle(string title, int year);
        Series FindByTitleInexact(string title);
        List<Series> FindAllByTitleInexact(string title);
        Series FindByPath(string path);
        void DeleteSeries(List<int> seriesIds, bool deleteFiles, bool addImportListExclusion);
        List<Series> GetAllSeries();
        List<Series> GetSeriesByStatus(SeriesStatusType status);
        Dictionary<int, Guid> AllSeriesForeignSeriesIds();
        Dictionary<int, string> GetAllSeriesPaths();
        Dictionary<int, List<int>> GetAllSeriesTags();
        List<Series> AllForTag(int tagId);
        Dictionary<int, int> GetAllSeriesQualityProfiles();
        Series UpdateSeries(Series series, bool publishUpdatedEvent = true);
        List<Series> UpdateSeries(List<Series> series, bool moveFiles);
        Series UpdateSeries(Series series, string sourcePath, string destinationPath, bool moveFiles);
        bool SeriesPathExists(string folder);
        void RemoveAddOptions(Series series);
        bool UpdateAutoTaggingTags(Series series);
        void UpdateTags(List<Series> series);
    }

    public class SeriesService : ISeriesService, IHandle<ApplicationStartedEvent>
    {
        private readonly ISeriesRepository _seriesRepository;
        private readonly IEventAggregator _eventAggregator;
        private readonly IBuildSeriesPaths _seriesPathBuilder;
        private readonly IAutoTaggingService _autoTaggingService;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IWorkCollectionRepository _collectionRepository;
        private readonly ISeriesPathClashService _seriesPathClashService;
        private readonly Logger _logger;

        public SeriesService(ISeriesRepository seriesRepository,
                             IEventAggregator eventAggregator,
                             IBuildSeriesPaths seriesPathBuilder,
                             IAutoTaggingService autoTaggingService,
                             IManageCommandQueue commandQueueManager,
                             IWorkCollectionRepository collectionRepository,
                             ISeriesPathClashService seriesPathClashService,
                             Logger logger)
        {
            _seriesRepository = seriesRepository;
            _eventAggregator = eventAggregator;
            _seriesPathBuilder = seriesPathBuilder;
            _autoTaggingService = autoTaggingService;
            _commandQueueManager = commandQueueManager;
            _collectionRepository = collectionRepository;
            _seriesPathClashService = seriesPathClashService;
            _logger = logger;
        }

        public Series GetSeries(int seriesId)
        {
            return _seriesRepository.Get(seriesId);
        }

        public List<Series> GetSeries(IEnumerable<int> seriesIds)
        {
            return _seriesRepository.Get(seriesIds).ToList();
        }

        public List<Series> FindSeries(IEnumerable<int> seriesIds)
        {
            return _seriesRepository.FindByIds(seriesIds.ToList());
        }

        public Series AddSeries(Series newSeries)
        {
            _seriesRepository.Insert(newSeries);
            _eventAggregator.PublishEvent(new SeriesAddedEvent(GetSeries(newSeries.Id)));

            return newSeries;
        }

        public List<Series> AddSeries(List<Series> newSeries)
        {
            _seriesRepository.InsertMany(newSeries);
            _eventAggregator.PublishEvent(new SeriesImportedEvent(newSeries.Select(s => s.Id).ToList()));

            return newSeries;
        }

        public Series FindByForeignSeriesId(Guid foreignSeriesId)
        {
            return _seriesRepository.FindByForeignSeriesId(foreignSeriesId);
        }

        public List<Series> FindAllByTitle(string title)
        {
            return _seriesRepository.FindAllByTitle(title.CleanSeriesTitle());
        }

        public Series FindByTitleInexact(string title)
        {
            var matches = FindAllByTitleInexact(title);

            if (matches.Count > 1)
            {
                _logger.Debug("Multiple series equally match title {0}, unable to select one", title);
                return null;
            }

            return matches.SingleOrDefault();
        }

        public List<Series> FindAllByTitleInexact(string title)
        {
            var cleanTitle = title.CleanSeriesTitle();
            var list = _seriesRepository.FindByTitleInexact(cleanTitle);

            if (list.Count <= 1)
            {
                return list;
            }

            var query = RankByPosition(list, cleanTitle);
            var matches = query.Where(s => s.Position == query[0].Position && s.Length == query[0].Length)
                               .Select(s => s.Series)
                               .Distinct()
                               .ToList();

            if (matches.Count == 1)
            {
                _logger.Debug("Multiple series matched {0} from title {1}", matches[0].Title, title);
                foreach (var entry in list)
                {
                    _logger.Debug("Multiple series match candidate: {0} cleantitle: {1}", entry.Title, entry.CleanTitle);
                }
            }

            return matches;
        }

        private List<TitleRank> RankByPosition(List<Series> list, string cleanTitle)
        {
            return list.SelectMany(series => new[] { series.CleanTitle, series.CleanOriginalTitle }
                           .Where(t => t.IsNotNullOrWhiteSpace())
                           .Select(t => new TitleRank(cleanTitle.IndexOf(t, StringComparison.Ordinal), t.Length, series)))
                       .Where(s => s.Position >= 0)
                       .OrderBy(s => s.Position)
                       .ThenByDescending(s => s.Length)
                       .ToList();
        }

        public Series FindByPath(string path)
        {
            return _seriesRepository.FindByPath(path);
        }

        public List<Series> FindAllByTitle(string title, int year)
        {
            return _seriesRepository.FindAllByTitle(title.CleanSeriesTitle(), year);
        }

        public void DeleteSeries(List<int> seriesIds, bool deleteFiles, bool addImportListExclusion)
        {
            var series = _seriesRepository.Get(seriesIds).ToList();
            _seriesRepository.DeleteMany(seriesIds);
            _eventAggregator.PublishEvent(new SeriesDeletedEvent(series, deleteFiles, addImportListExclusion));
        }

        public List<Series> GetAllSeries()
        {
            return _seriesRepository.All().ToList();
        }

        public List<Series> GetSeriesByStatus(SeriesStatusType status)
        {
            return _seriesRepository.FindByStatus(status);
        }

        public Dictionary<int, Guid> AllSeriesForeignSeriesIds()
        {
            return _seriesRepository.AllSeriesForeignSeriesIds();
        }

        public Dictionary<int, string> GetAllSeriesPaths()
        {
            return _seriesRepository.AllSeriesPaths();
        }

        public Dictionary<int, List<int>> GetAllSeriesTags()
        {
            return _seriesRepository.AllSeriesTags();
        }

        public Dictionary<int, int> GetAllSeriesQualityProfiles()
        {
            return _seriesRepository.AllSeriesQualityProfiles();
        }

        public List<Series> AllForTag(int tagId)
        {
            return GetAllSeries().Where(s => s.Tags.Contains(tagId))
                                 .ToList();
        }

        public Series UpdateSeries(Series series, bool publishUpdatedEvent = true)
        {
            var storedSeries = GetSeries(series.Id);
            UpdateOrderingFromEdition(series, storedSeries);

            // Never update AddOptions when updating a series, keep it the same as the existing stored series.
            series.AddOptions = storedSeries.AddOptions;
            UpdateAutoTaggingTags(series);

            var updatedSeries = _seriesRepository.Update(series);
            if (publishUpdatedEvent)
            {
                _eventAggregator.PublishEvent(new SeriesEditedEvent(updatedSeries, storedSeries));
            }

            return updatedSeries;
        }

        public List<Series> UpdateSeries(List<Series> series, bool moveFiles)
        {
            _logger.Debug("Updating {0} series", series.Count);

            var pendingMoveSeriesIds = GetSeriesIdsWithPendingMove();
            var moveQueue = new List<BulkMoveSeries>();
            var newPaths = new Dictionary<int, string>();
            string destinationRootFolder = null;

            foreach (var s in series)
            {
                _logger.Trace("Updating: {0}", s.Title);

                if (!s.RootFolderPath.IsNullOrWhiteSpace())
                {
                    if (pendingMoveSeriesIds.Contains(s.Id))
                    {
                        _logger.Warn("Series '{0}' is already being moved from {1} to {2}, skipping path update.", s.Title, s.Path, s.PendingPath);
                    }
                    else
                    {
                        var updatedPath = _seriesPathBuilder.BuildPath(s, !moveFiles);
                        newPaths[s.Id] = updatedPath;

                        if (moveFiles)
                        {
                            s.PendingPath = updatedPath;
                            moveQueue.Add(new BulkMoveSeries { SeriesId = s.Id, SourcePath = s.Path });
                            destinationRootFolder = s.RootFolderPath;

                            _logger.Trace("Path for '{0}' will be updated from {1} to {2} after files are moved successfully", s.Title, s.Path, updatedPath);
                        }
                        else
                        {
                            s.Path = updatedPath;
                            s.PendingPath = null;

                            _logger.Trace("Changing path for {0} to {1}", s.Title, s.Path);
                        }
                    }
                }
                else
                {
                    _logger.Trace("Not changing path for: {0}", s.Title);
                }

                UpdateAutoTaggingTags(s);
            }

            var clash = _seriesPathClashService.FindClash(series, newPaths, pendingMoveSeriesIds);

            if (clash != null)
            {
                throw new ValidationException(new List<ValidationFailure> { clash });
            }

            _seriesRepository.UpdateMany(series);
            _logger.Debug("{0} series updated", series.Count);
            _eventAggregator.PublishEvent(new SeriesBulkEditedEvent(series));

            if (moveQueue.Any())
            {
                _commandQueueManager.Push(new BulkMoveSeriesCommand
                {
                    DestinationRootFolder = destinationRootFolder,
                    Series = moveQueue
                });
            }

            return series;
        }

        public Series UpdateSeries(Series series, string sourcePath, string destinationPath, bool moveFiles)
        {
            var queueMove = false;

            if (GetSeriesIdsWithPendingMove().Contains(series.Id))
            {
                series.Path = sourcePath;

                _logger.Warn("Series '{0}' is already being moved from {1} to {2}, skipping path update.", series.Title, series.Path, series.PendingPath);
            }
            else if (moveFiles)
            {
                series.Path = sourcePath;
                series.PendingPath = destinationPath;
                queueMove = true;

                _logger.Trace("Path for '{0}' will be updated from {1} to {2} after files are moved successfully", series.Title, series.Path, destinationPath);
            }
            else
            {
                series.Path = destinationPath;
                series.PendingPath = null;

                _logger.Trace("Changing path for {0} to {1}", series.Title, series.Path);
            }

            var updatedSeries = UpdateSeries(series);

            if (queueMove)
            {
                _commandQueueManager.Push(new MoveSeriesCommand
                {
                    SeriesId = series.Id,
                    SourcePath = sourcePath,
                    DestinationPath = destinationPath
                },
                    trigger: CommandTrigger.Manual);
            }

            return updatedSeries;
        }

        private HashSet<int> GetSeriesIdsWithPendingMove()
        {
            var seriesIds = new HashSet<int>();

            foreach (var command in _commandQueueManager.All())
            {
                if (command.Status is not (CommandStatus.Queued or CommandStatus.Started))
                {
                    continue;
                }

                if (command.Body is MoveSeriesCommand moveCommand)
                {
                    seriesIds.Add(moveCommand.SeriesId);
                }
                else if (command.Body is BulkMoveSeriesCommand bulkCommand)
                {
                    foreach (var m in bulkCommand.Series)
                    {
                        seriesIds.Add(m.SeriesId);
                    }
                }
            }

            return seriesIds;
        }

        [EventHandleOrder(EventHandleOrder.Last)]
        public void Handle(ApplicationStartedEvent message)
        {
            ClearStalePendingPaths();
        }

        private void ClearStalePendingPaths()
        {
            var seriesWithPendingPath = _seriesRepository.All()
                .Where(s => s.PendingPath.IsNotNullOrWhiteSpace())
                .ToList();

            if (seriesWithPendingPath.Empty())
            {
                return;
            }

            var pendingMoveSeriesIds = GetSeriesIdsWithPendingMove();
            var staleSeries = seriesWithPendingPath.Where(s => !pendingMoveSeriesIds.Contains(s.Id)).ToList();

            if (staleSeries.Empty())
            {
                return;
            }

            foreach (var series in staleSeries)
            {
                _logger.Warn("Series '{0}' has a stale PendingPath ({1}) left over from an interrupted move, clearing it.", series.Title, series.PendingPath);
                series.PendingPath = null;
            }

            _seriesRepository.SetFields(staleSeries, s => s.PendingPath);
        }

        public bool SeriesPathExists(string folder)
        {
            return _seriesRepository.SeriesPathExists(folder);
        }

        public void RemoveAddOptions(Series series)
        {
            _seriesRepository.SetFields(series, s => s.AddOptions);
        }

        public bool UpdateAutoTaggingTags(Series series)
        {
            _logger.Trace("Updating tags for {0}", series);

            var tagsAdded = new HashSet<int>();
            var tagsRemoved = new HashSet<int>();
            var changes = _autoTaggingService.GetTagChanges(series);

            foreach (var tag in changes.TagsToRemove)
            {
                if (series.Tags.Contains(tag))
                {
                    series.Tags.Remove(tag);
                    tagsRemoved.Add(tag);
                }
            }

            foreach (var tag in changes.TagsToAdd)
            {
                if (!series.Tags.Contains(tag))
                {
                    series.Tags.Add(tag);
                    tagsAdded.Add(tag);
                }
            }

            if (tagsAdded.Any() || tagsRemoved.Any())
            {
                _logger.Debug("Updated tags for '{0}'. Added: {1}, Removed: {2}", series.Title, tagsAdded.Count, tagsRemoved.Count);

                return true;
            }

            _logger.Debug("Tags not updated for '{0}'", series.Title);

            return false;
        }

        public void UpdateTags(List<Series> series)
        {
            if (series.Count == 0)
            {
                return;
            }

            _seriesRepository.SetFields(series, s => s.Tags);
            _eventAggregator.PublishEvent(new SeriesBulkEditedEvent(series));
        }

        private void UpdateOrderingFromEdition(Series series, Series storedSeries)
        {
            if (!series.SelectedCollectionId.HasValue || series.SelectedCollectionId == storedSeries.SelectedCollectionId)
            {
                return;
            }

            var collection = _collectionRepository.Find(series.SelectedCollectionId.Value);

            if (collection == null)
            {
                return;
            }

            series.Ordering = DefaultCollectionSelector.OrderingFor(collection.Kind);
        }

        private sealed record TitleRank(int Position, int Length, Series Series);
    }
}
