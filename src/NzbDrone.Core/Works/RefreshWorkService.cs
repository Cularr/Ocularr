using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Profiles.Qualities;

namespace NzbDrone.Core.Works
{
    public interface IRefreshWorkService
    {
        List<Work> RefreshWorks(Series series, SeriesInfo seriesInfo);
    }

    public class RefreshWorkService : IRefreshWorkService
    {
        private readonly IWorkRepository _workRepository;
        private readonly IWorkBindingRepository _bindingRepository;
        private readonly IWorkCollectionRepository _collectionRepository;
        private readonly IWorkCollectionMemberRepository _memberRepository;
        private readonly IWorkFileStateService _fileStateService;
        private readonly IWorkLayoutService _layoutService;
        private readonly IQualityProfileService _qualityProfileService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public RefreshWorkService(IWorkRepository workRepository,
                                  IWorkBindingRepository bindingRepository,
                                  IWorkCollectionRepository collectionRepository,
                                  IWorkCollectionMemberRepository memberRepository,
                                  IWorkFileStateService fileStateService,
                                  IWorkLayoutService layoutService,
                                  IQualityProfileService qualityProfileService,
                                  IEventAggregator eventAggregator,
                                  Logger logger)
        {
            _workRepository = workRepository;
            _bindingRepository = bindingRepository;
            _collectionRepository = collectionRepository;
            _memberRepository = memberRepository;
            _fileStateService = fileStateService;
            _layoutService = layoutService;
            _qualityProfileService = qualityProfileService;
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

            var works = SyncWorks(series, seriesInfo, out var added, out var updated, out var removed, out var changed);
            SyncCollections(series, seriesInfo.Collections, works, seriesInfo.WorksStale);
            var bindings = SyncBindings(series, seriesInfo.Bindings, works, seriesInfo.WorksStale);
            MonitorAddedByVolume(added, bindings, works);
            UnmonitorReaddedWorks(series, added, works.Count > added.Count || removed.Any());
            _fileStateService.Recalculate(series.Id);
            _layoutService.Recalculate(series);
            _eventAggregator.PublishEvent(new WorkInfoRefreshedEvent(series, added, updated, removed));

            _logger.Info("Finished work refresh for series: {0}.", series);

            return changed;
        }

        private Dictionary<Guid, Work> SyncWorks(Series series, SeriesInfo seriesInfo, out List<Work> added, out List<Work> updated, out List<Work> removed, out List<Work> changed)
        {
            var existing = _workRepository.GetBySeriesId(series.Id).ToDictionary(w => w.ForeignWorkId);

            foreach (var (oldId, newId) in seriesInfo.WorkReplacements)
            {
                if (!existing.ContainsKey(newId) && existing.Remove(oldId, out var replaced))
                {
                    replaced.ForeignWorkId = newId;
                    existing[newId] = replaced;
                }
            }

            var monitorNew = existing.Count == 0 ? series.Monitored : series.MonitorNewItems == NewItemMonitorTypes.All;
            var toInsert = new List<Work>();
            var toUpdate = new List<Work>();
            var toChange = new List<Work>();
            var result = new Dictionary<Guid, Work>();

            foreach (var remote in seriesInfo.Works.DistinctBy(w => w.ForeignWorkId))
            {
                if (existing.Remove(remote.ForeignWorkId, out var work))
                {
                    toUpdate.Add(work);

                    if (HasTagChanges(work, remote))
                    {
                        toChange.Add(work);
                    }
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

                work.Kind = remote.Kind;
                work.CountType = remote.CountType;
                work.Number = remote.Number;
                work.NumberLabel = remote.NumberLabel;
                work.Title = remote.Title;
                work.Overview = remote.Overview;
                work.ReleaseDate = remote.ReleaseDate;
                work.ReleaseDateUtc = remote.ReleaseDateUtc;
                work.PageCount = remote.PageCount;
                work.Images = remote.Images;

                result[work.ForeignWorkId] = work;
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
            _workRepository.UpdateMany(toUpdate);
            _workRepository.InsertMany(toInsert);

            _logger.Debug("Works for {0}: {1} new, {2} updated, {3} removed", series, toInsert.Count, toUpdate.Count, existing.Count);

            added = toInsert;
            updated = toUpdate;
            removed = existing.Values.ToList();
            changed = toChange;

            return result;
        }

        private static bool HasTagChanges(Work work, Work remote)
        {
            return work.Kind != remote.Kind ||
                   work.Number != remote.Number ||
                   work.NumberLabel != remote.NumberLabel ||
                   work.Title != remote.Title ||
                   work.Overview != remote.Overview ||
                   work.ReleaseDate != remote.ReleaseDate;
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
                    collection.Format = remote.Collection.Format;
                    collection.ForeignEditionId = remote.Collection.ForeignEditionId;
                    collection.EditionName = remote.Collection.EditionName;
                    _collectionRepository.Update(collection);
                }
                else
                {
                    collection = remote.Collection;
                    collection.SeriesId = series.Id;
                    _collectionRepository.Insert(collection);
                }

                var position = 0;

                foreach (var workId in remote.WorkIds.Distinct())
                {
                    if (works.TryGetValue(workId, out var work))
                    {
                        members.Add(new WorkCollectionMember
                        {
                            SeriesId = series.Id,
                            CollectionId = collection.Id,
                            WorkId = work.Id,
                            Position = ++position
                        });
                    }
                }
            }

            if (keepMissing)
            {
                existing.Clear();
            }

            _collectionRepository.DeleteMany(existing.Values.ToList());

            if (series.SelectedCollectionId.HasValue && existing.Values.Any(c => c.Id == series.SelectedCollectionId.Value))
            {
                series.SelectedCollectionId = null;
            }

            SyncMembers(series, members, keepMissing);

            if (!series.SelectedCollectionId.HasValue)
            {
                series.SelectedCollectionId = SelectDefaultCollection(series, _collectionRepository.GetBySeriesId(series.Id), members)?.Id;
            }
        }

        private WorkCollection SelectDefaultCollection(Series series, List<WorkCollection> collections, List<WorkCollectionMember> members)
        {
            var sizes = members.GroupBy(m => m.CollectionId).ToDictionary(g => g.Key, g => g.Count());
            var bySize = collections.OrderByDescending(c => sizes.GetValueOrDefault(c.Id)).ThenBy(c => c.Id).ToList();
            var preferred = _qualityProfileService.GetAcceptableLanguages(series.QualityProfileId, series.OriginalLanguage);

            Language CollectionLanguage(WorkCollection collection) =>
                collection.Language.IsNullOrWhiteSpace() ? null : IsoLanguages.Find(collection.Language)?.Language;

            return preferred.Append(Language.English)
                       .Select(language => bySize.FirstOrDefault(c => CollectionLanguage(c) == language))
                       .FirstOrDefault(c => c != null)
                   ?? bySize.FirstOrDefault();
        }

        private List<WorkBinding> SyncBindings(Series series, List<ForeignWorkBinding> remoteBindings, Dictionary<Guid, Work> works, bool keepMissing)
        {
            var bindings = remoteBindings
                .Where(b => b.ParentWorkId != b.ChildWorkId && works.ContainsKey(b.ParentWorkId) && works.ContainsKey(b.ChildWorkId))
                .Select(b => new WorkBinding
                {
                    SeriesId = series.Id,
                    ParentWorkId = works[b.ParentWorkId].Id,
                    ChildWorkId = works[b.ChildWorkId].Id
                })
                .DistinctBy(b => new { b.ParentWorkId, b.ChildWorkId })
                .ToList();

            var existing = _bindingRepository.GetBySeriesId(series.Id).ToDictionary(b => new { b.ParentWorkId, b.ChildWorkId });
            var newBindings = bindings.Where(b => !existing.Remove(new { b.ParentWorkId, b.ChildWorkId })).ToList();

            if (keepMissing)
            {
                existing.Clear();
            }

            _bindingRepository.DeleteMany(existing.Values.ToList());
            _bindingRepository.InsertMany(newBindings);

            return bindings;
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

        private void UnmonitorReaddedWorks(Series series, List<Work> added, bool hasExisting)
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
                _logger.Warn("Series {0} ({1}) had {2} old works appear, please check monitored status.", series.ForeignSeriesId, series.Title, oldWorks.Count);
                return;
            }

            threshold = DateTime.UtcNow.AddDays(-1);

            var released = added.Where(w => w.Monitored && w.ReleaseDateUtc.HasValue && w.ReleaseDateUtc.Value.Before(threshold)).ToList();
            released.ForEach(w => w.Monitored = false);
            _workRepository.SetMonitored(released.Select(w => w.Id), false);

            _logger.Warn("Series {0} ({1}) had {2} old works appear, unmonitored released works to prevent unexpected downloads.", series.ForeignSeriesId, series.Title, oldWorks.Count);
        }

        private void MonitorAddedByVolume(List<Work> added, List<WorkBinding> bindings, Dictionary<Guid, Work> works)
        {
            var worksById = works.Values.ToDictionary(w => w.Id);
            var changed = new List<Work>();

            foreach (var work in added.Where(w => w.Kind != WorkKind.Volume))
            {
                var volumes = bindings.Where(b => b.ChildWorkId == work.Id)
                    .Select(b => worksById[b.ParentWorkId])
                    .Where(p => p.Kind == WorkKind.Volume)
                    .ToList();

                if (volumes.Any() && work.Monitored != volumes.Any(v => v.Monitored))
                {
                    work.Monitored = !work.Monitored;
                    changed.Add(work);
                }
            }

            _workRepository.SetMonitored(changed.Where(w => w.Monitored).Select(w => w.Id), true);
            _workRepository.SetMonitored(changed.Where(w => !w.Monitored).Select(w => w.Id), false);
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
