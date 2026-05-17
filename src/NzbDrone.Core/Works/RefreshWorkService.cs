using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MetadataSource;

namespace NzbDrone.Core.Works
{
    public interface IRefreshWorkService
    {
        void RefreshWorks(Series series, SeriesInfo seriesInfo);
    }

    public class RefreshWorkService : IRefreshWorkService
    {
        private readonly IWorkRepository _workRepository;
        private readonly IWorkBindingRepository _bindingRepository;
        private readonly IWorkCollectionRepository _collectionRepository;
        private readonly IWorkCollectionMemberRepository _memberRepository;
        private readonly IWorkFileStateService _fileStateService;
        private readonly Logger _logger;

        public RefreshWorkService(IWorkRepository workRepository,
                                  IWorkBindingRepository bindingRepository,
                                  IWorkCollectionRepository collectionRepository,
                                  IWorkCollectionMemberRepository memberRepository,
                                  IWorkFileStateService fileStateService,
                                  Logger logger)
        {
            _workRepository = workRepository;
            _bindingRepository = bindingRepository;
            _collectionRepository = collectionRepository;
            _memberRepository = memberRepository;
            _fileStateService = fileStateService;
            _logger = logger;
        }

        public void RefreshWorks(Series series, SeriesInfo seriesInfo)
        {
            if (seriesInfo.Works.Count == 0)
            {
                _logger.Warn("No works received for {0}, keeping existing works", series);
                return;
            }

            var works = SyncWorks(series, seriesInfo.Works);
            SyncCollections(series, seriesInfo.Collections, works);
            SyncBindings(series, seriesInfo.Bindings, works);
            _fileStateService.Recalculate(series.Id);

            _logger.Debug("Finished work refresh for {0}", series);
        }

        private Dictionary<Guid, Work> SyncWorks(Series series, List<Work> remoteWorks)
        {
            var existing = _workRepository.GetBySeriesId(series.Id).ToDictionary(w => w.ForeignWorkId);
            var monitorNew = existing.Count == 0 ? series.Monitored : series.MonitorNewItems == NewItemMonitorTypes.All;
            var toInsert = new List<Work>();
            var toUpdate = new List<Work>();
            var result = new Dictionary<Guid, Work>();

            foreach (var remote in remoteWorks.DistinctBy(w => w.ForeignWorkId))
            {
                if (existing.Remove(remote.ForeignWorkId, out var work))
                {
                    toUpdate.Add(work);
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

            _workRepository.DeleteMany(existing.Values.ToList());
            _workRepository.UpdateMany(toUpdate);
            _workRepository.InsertMany(toInsert);

            _logger.Debug("Works for {0}: {1} new, {2} updated, {3} removed", series, toInsert.Count, toUpdate.Count, existing.Count);

            return result;
        }

        private void SyncCollections(Series series, List<ForeignWorkCollection> remoteCollections, Dictionary<Guid, Work> works)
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

            _collectionRepository.DeleteMany(existing.Values.ToList());

            if (series.SelectedCollectionId.HasValue && existing.Values.Any(c => c.Id == series.SelectedCollectionId.Value))
            {
                series.SelectedCollectionId = null;
            }

            _memberRepository.DeleteBySeriesId(series.Id);
            _memberRepository.InsertMany(members);
        }

        private void SyncBindings(Series series, List<ForeignWorkBinding> remoteBindings, Dictionary<Guid, Work> works)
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

            _bindingRepository.DeleteBySeriesId(series.Id);
            _bindingRepository.InsertMany(bindings);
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
