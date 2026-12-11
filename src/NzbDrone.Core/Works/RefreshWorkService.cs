using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Works.Events;

namespace NzbDrone.Core.Works
{
    public interface IRefreshWorkService
    {
        List<Work> RefreshWorks(Series series, SeriesInfo seriesInfo);
    }

    public class RefreshWorkService : IRefreshWorkService
    {
        private readonly IWorkRepository _workRepository;
        private readonly IWorkMergeRepository _mergeRepository;
        private readonly IWorkBindingRepository _bindingRepository;
        private readonly IWorkCollectionRepository _collectionRepository;
        private readonly IWorkCollectionMemberRepository _memberRepository;
        private readonly IWorkFileStateService _fileStateService;
        private readonly IWorkLayoutService _layoutService;
        private readonly IWorkInheritanceService _inheritanceService;
        private readonly IWorkTitleService _titleService;
        private readonly IEditionSelectionService _editionSelectionService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public RefreshWorkService(IWorkRepository workRepository,
                                  IWorkMergeRepository mergeRepository,
                                  IWorkBindingRepository bindingRepository,
                                  IWorkCollectionRepository collectionRepository,
                                  IWorkCollectionMemberRepository memberRepository,
                                  IWorkFileStateService fileStateService,
                                  IWorkLayoutService layoutService,
                                  IWorkInheritanceService inheritanceService,
                                  IWorkTitleService titleService,
                                  IEditionSelectionService editionSelectionService,
                                  IEventAggregator eventAggregator,
                                  Logger logger)
        {
            _workRepository = workRepository;
            _mergeRepository = mergeRepository;
            _bindingRepository = bindingRepository;
            _collectionRepository = collectionRepository;
            _memberRepository = memberRepository;
            _fileStateService = fileStateService;
            _layoutService = layoutService;
            _inheritanceService = inheritanceService;
            _titleService = titleService;
            _editionSelectionService = editionSelectionService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public List<Work> RefreshWorks(Series series, SeriesInfo seriesInfo)
        {
            if (seriesInfo.Works.Count == 0)
            {
                _logger.Warn("No works received for {0}, keeping existing works", series);
                return new List<Work>();
            }

            _logger.Info("Starting work info refresh for: {0}", series);
            var previouslySharing = _fileStateService.GetSharingSeriesIds(series.Id);
            var works = SyncWorks(series, seriesInfo, out var added, out var inserted, out var updated, out var removed, out var changed, out var successCount, out var failCount);
            SyncCollections(series, seriesInfo.GetEditionCollections(), works, seriesInfo.WorksStale);
            var newBindings = SyncBindings(series, seriesInfo.Bindings, works, seriesInfo.WorksStale, out var rebound);
            changed = changed.Concat(works.Values.Where(w => rebound.Contains(w.Id) && !inserted.Contains(w))).DistinctBy(w => w.Id).ToList();
            _fileStateService.Recalculate(series.Id, previouslySharing);
            var hasExisting = works.Count > added.Count || removed.Any();
            _layoutService.Recalculate(series, hasExisting ? added : new List<Work>());
            _inheritanceService.Inherit(series.Id, added, newBindings);
            UnmonitorReaddedWorks(series, added, inserted, hasExisting);
            _eventAggregator.PublishEvent(new WorkInfoRefreshedEvent(series, added, updated, removed));

            _logger.Info(failCount != 0 ? "Finished work refresh for series: {0}. Successful: {1} - Failed: {2} " : "Finished work refresh for series: {0}.", series, successCount, failCount);

            return changed;
        }

        private Dictionary<Guid, Work> SyncWorks(Series series, SeriesInfo seriesInfo, out List<Work> added, out List<Work> inserted, out List<Work> updated, out List<Work> removed, out List<Work> changed, out int successCount, out int failCount)
        {
            var existing = _workRepository.GetBySeriesId(series.Id).ToDictionary(w => w.ForeignWorkId);
            var merged = new HashSet<Guid>();

            foreach (var (oldId, newId) in seriesInfo.WorkReplacements)
            {
                if (oldId == newId || !existing.Remove(oldId, out var replaced))
                {
                    continue;
                }

                merged.Add(newId);

                if (existing.TryGetValue(newId, out var kept))
                {
                    _mergeRepository.Merge(replaced.Id, kept.Id);
                    continue;
                }

                var target = _workRepository.FindByForeignWorkIds(new[] { newId }).SingleOrDefault();

                if (target != null)
                {
                    _mergeRepository.Merge(replaced.Id, target.Id);
                    replaced.Id = target.Id;
                }

                replaced.ForeignWorkId = newId;
                existing[newId] = replaced;
            }

            var monitorNew = existing.Count == 0 ? series.AddOptions.MonitorsOnAdd() : series.MonitorNewItems != NewItemMonitorTypes.None;
            var toInsert = new List<Work>();
            var toUpdate = new List<Work>();
            var toChange = new List<Work>();
            var toLink = new List<Work>();
            var result = new Dictionary<Guid, Work>();
            var remotes = seriesInfo.Works.DistinctBy(w => w.ForeignWorkId).ToList();
            var shared = _workRepository.FindByForeignWorkIds(remotes.Select(w => w.ForeignWorkId).Where(id => !existing.ContainsKey(id)))
                .ToDictionary(w => w.ForeignWorkId);
            _titleService.PickOwnerTitles(series, remotes, existing.Values.Concat(shared.Values));
            successCount = 0;
            failCount = 0;

            foreach (var remote in remotes)
            {
                try
                {
                    if (existing.Remove(remote.ForeignWorkId, out var work))
                    {
                        toUpdate.Add(work);

                        if (HasTagChanges(work, remote) || merged.Contains(remote.ForeignWorkId))
                        {
                            toChange.Add(work);
                        }
                    }
                    else if (shared.TryGetValue(remote.ForeignWorkId, out work))
                    {
                        work.SeriesId = series.Id;
                        work.Monitored = monitorNew;
                        work.Added = DateTime.UtcNow;
                        toLink.Add(work);
                    }
                    else
                    {
                        work = new Work
                        {
                            SeriesId = series.Id,
                            ForeignWorkId = remote.ForeignWorkId,
                            Monitored = monitorNew,
                            Added = DateTime.UtcNow
                        };

                        toInsert.Add(work);
                    }

                    work.ForeignSeriesId = remote.ForeignSeriesId;
                    work.Kind = remote.Kind;
                    work.CountType = remote.CountType;
                    work.Number = remote.Number;
                    work.NumberLabel = remote.NumberLabel;
                    work.Title = remote.Title;
                    work.MainTitle = remote.MainTitle;
                    work.Titles = remote.Titles;
                    work.Overview = remote.Overview;
                    work.ReleaseDate = remote.ReleaseDate;
                    work.ReleaseDateUtc = remote.ReleaseDateUtc;
                    work.PageCount = remote.PageCount;
                    work.Isbn = remote.Isbn;
                    work.Images = remote.Images;

                    result[work.ForeignWorkId] = work;
                    successCount++;
                }
                catch (Exception e)
                {
                    _logger.Fatal(e, "An error has occurred while updating work info for series {0}. {1}", series, remote);
                    failCount++;
                }
            }

            if (seriesInfo.WorksStale)
            {
                foreach (var kept in existing.Values)
                {
                    result[kept.ForeignWorkId] = kept;
                }

                existing.Clear();
            }

            _workRepository.DeleteMany(existing.Values.ToList());
            _workRepository.InsertLinks(toLink);
            _workRepository.UpdateMany(toUpdate.Concat(toLink).ToList());
            _workRepository.InsertMany(toInsert);

            _logger.Debug("Works for {0}: {1} new, {2} linked, {3} updated, {4} removed", series, toInsert.Count, toLink.Count, toUpdate.Count, existing.Count);

            added = toInsert.Concat(toLink).ToList();
            inserted = toInsert;
            updated = toUpdate;
            removed = existing.Values.ToList();
            var unlinked = _workRepository.FindByForeignWorkIds(existing.Keys);
            _titleService.UpdateTitles(unlinked.Select(w => w.Id));

            changed = toChange.Concat(toLink)
                              .Concat(unlinked)
                              .ToList();

            return result;
        }

        private static bool HasTagChanges(Work work, Work remote)
        {
            return work.Kind != remote.Kind ||
                   work.Number != remote.Number ||
                   work.NumberLabel != remote.NumberLabel ||
                   work.Title != remote.Title ||
                   !work.Titles.Select(t => new { t.Language, t.Title }).SequenceEqual(remote.Titles.Select(t => new { t.Language, t.Title })) ||
                   work.Overview != remote.Overview ||
                   work.ReleaseDate != remote.ReleaseDate ||
                   work.Isbn != remote.Isbn;
        }

        private void SyncCollections(Series series, List<ForeignWorkCollection> remoteCollections, Dictionary<Guid, Work> works, bool keepMissing)
        {
            var existing = _collectionRepository.GetBySeriesId(series.Id)
                .GroupBy(CollectionKey)
                .ToDictionary(g => g.Key, g => g.First());
            var members = new List<WorkCollectionMember>();

            foreach (var remote in remoteCollections.DistinctBy(c => CollectionKey(c.Collection)))
            {
                var key = CollectionKey(remote.Collection);

                if (existing.Remove(key, out var collection))
                {
                    collection.Kind = remote.Collection.Kind;
                    collection.Language = remote.Collection.Language;
                    collection.Medium = remote.Collection.Medium;
                    collection.ForeignEditionId = remote.Collection.ForeignEditionId;
                    collection.EditionName = remote.Collection.EditionName;
                    _collectionRepository.SetFields(collection, c => c.Kind, c => c.Language, c => c.Medium, c => c.ForeignEditionId, c => c.EditionName);
                }
                else
                {
                    collection = remote.Collection;
                    collection.SeriesId = series.Id;
                    _collectionRepository.Insert(collection);
                }

                members.AddRange(remote.MapMembers(collection.Id, works, series.Id));
            }

            if (keepMissing)
            {
                existing.Clear();
            }

            _collectionRepository.DeleteMany(existing.Values.ToList());

            var removedSelected = existing.Values.FirstOrDefault(c => c.Id == series.SelectedCollectionId);

            if (removedSelected != null)
            {
                series.SelectedCollectionId = null;
            }

            SyncMembers(series, members, keepMissing);

            if (!series.SelectedCollectionId.HasValue)
            {
                series.SelectedCollectionId = _editionSelectionService.SelectDefault(series, _collectionRepository.GetBySeriesId(series.Id), members, removedSelected?.Monitored)?.Id;
            }
        }

        private List<WorkBinding> SyncBindings(Series series, List<ForeignWorkBinding> remoteBindings, Dictionary<Guid, Work> works, bool keepMissing, out HashSet<int> rebound)
        {
            var bindings = ForeignWorkBinding.Map(remoteBindings, works, series.Id);

            var existing = _bindingRepository.GetBySeriesId(series.Id).ToDictionary(b => new { b.ParentWorkId, b.ChildWorkId });
            var newBindings = new List<WorkBinding>();
            var moved = new List<WorkBinding>();

            foreach (var binding in bindings)
            {
                if (!existing.Remove(new { binding.ParentWorkId, binding.ChildWorkId }, out var kept))
                {
                    newBindings.Add(binding);
                }
                else if (kept.Position != binding.Position)
                {
                    kept.Position = binding.Position;
                    moved.Add(kept);
                }
            }

            if (keepMissing)
            {
                existing.Clear();
            }

            _bindingRepository.DeleteMany(existing.Values.ToList());
            _bindingRepository.InsertMany(newBindings);
            _bindingRepository.SetFields(moved, b => b.Position);
            rebound = newBindings.Concat(existing.Values).Select(b => b.ParentWorkId).ToHashSet();

            return newBindings;
        }

        private void SyncMembers(Series series, List<WorkCollectionMember> members, bool keepMissing)
        {
            var existing = _memberRepository.GetBySeriesId(series.Id)
                .GroupBy(m => new { m.CollectionId, m.WorkId })
                .ToDictionary(g => g.Key, g => g.First());
            var toInsert = new List<WorkCollectionMember>();
            var toUpdate = new List<WorkCollectionMember>();
            var lastPositions = existing.Values.GroupBy(m => m.CollectionId).ToDictionary(g => g.Key, g => g.Max(m => m.Position));

            foreach (var member in members.DistinctBy(m => new { m.CollectionId, m.WorkId }))
            {
                if (!existing.Remove(new { member.CollectionId, member.WorkId }, out var stored))
                {
                    if (keepMissing)
                    {
                        member.Position += lastPositions.GetValueOrDefault(member.CollectionId);
                    }

                    toInsert.Add(member);
                }
                else if (!keepMissing && stored.Position != member.Position)
                {
                    stored.Position = member.Position;
                    toUpdate.Add(stored);
                }
            }

            if (keepMissing)
            {
                existing.Clear();
            }

            _memberRepository.DeleteMany(existing.Values.ToList());
            _memberRepository.UpdateMany(toUpdate);
            _memberRepository.InsertMany(toInsert);
        }

        private void UnmonitorReaddedWorks(Series series, List<Work> added, List<Work> inserted, bool hasExisting)
        {
            if (series.AddOptions != null)
            {
                return;
            }

            var threshold = DateTime.UtcNow.AddDays(-14);
            var oldWorks = added.Where(w => w.ReleaseDateUtc.HasValue && w.ReleaseDateUtc.Value.Before(threshold)).ToList();

            if (oldWorks.Empty())
            {
                return;
            }

            if (hasExisting)
            {
                var appeared = oldWorks.Intersect(inserted).ToList();

                if (appeared.Any())
                {
                    _logger.Warn("Series {0} ({1}) had {2} old works appear, please check monitored status.", series.ForeignSeriesId, series.Title, appeared.Count);
                }

                return;
            }

            threshold = DateTime.UtcNow.AddDays(-1);

            var released = added.Where(w => w.Monitored && w.ReleaseDateUtc.HasValue && w.ReleaseDateUtc.Value.Before(threshold)).ToList();
            released.ForEach(w => w.Monitored = false);
            _workRepository.SetMonitored(series.Id, released.Select(w => w.Id), false);

            _logger.Warn("Series {0} ({1}) had {2} old works appear, unmonitored released works to prevent unexpected downloads.", series.ForeignSeriesId, series.Title, oldWorks.Count);
        }

        private static CollectionIdentity CollectionKey(WorkCollection collection)
        {
            return collection.ForeignCollectionId.HasValue
                ? new CollectionIdentity(collection.ForeignCollectionId.Value, WorkKind.Unknown)
                : new CollectionIdentity(Guid.Empty, collection.Kind);
        }

        private readonly record struct CollectionIdentity(Guid Id, WorkKind Kind);
    }
}
