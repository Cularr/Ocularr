using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using NLog;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works.Events;

namespace NzbDrone.Core.Works
{
    public interface IWorkFileStateService
    {
        void Recalculate(int seriesId);
        void Recalculate(int seriesId, IEnumerable<int> previouslySharing);
        List<int> GetSharingSeriesIds(int seriesId);
        IDisposable DeferRecalculation();
    }

    public class WorkFileStateService : IWorkFileStateService
    {
        private readonly IWorkRepository _workRepository;
        private readonly IWorkBindingRepository _bindingRepository;
        private readonly IWorkFileWorkRepository _workFileWorkRepository;
        private readonly IMediaFileRepository _mediaFileRepository;
        private readonly IWorkLinkRepository _workLinkRepository;
        private readonly IEventAggregator _eventAggregator;
        private readonly AsyncLocal<HashSet<int>> _deferred = new();
        private readonly Logger _logger;

        public WorkFileStateService(IWorkRepository workRepository,
                                    IWorkBindingRepository bindingRepository,
                                    IWorkFileWorkRepository workFileWorkRepository,
                                    IMediaFileRepository mediaFileRepository,
                                    IWorkLinkRepository workLinkRepository,
                                    IEventAggregator eventAggregator,
                                    Logger logger)
        {
            _workRepository = workRepository;
            _bindingRepository = bindingRepository;
            _workFileWorkRepository = workFileWorkRepository;
            _mediaFileRepository = mediaFileRepository;
            _workLinkRepository = workLinkRepository;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public IDisposable DeferRecalculation()
        {
            if (_deferred.Value != null)
            {
                return new DeferredRecalculation(this, null);
            }

            _deferred.Value = new HashSet<int>();

            return new DeferredRecalculation(this, _deferred.Value);
        }

        public List<int> GetSharingSeriesIds(int seriesId)
        {
            return _workLinkRepository.GetSharingSeriesIds(seriesId);
        }

        public void Recalculate(int seriesId, IEnumerable<int> previouslySharing)
        {
            Recalculate(seriesId);

            var recalculated = GetSharingSeriesIds(seriesId).ToHashSet();

            foreach (var id in previouslySharing.Where(id => !recalculated.Contains(id)))
            {
                Recalculate(id);
                recalculated.UnionWith(GetSharingSeriesIds(id));
            }
        }

        public void Recalculate(int seriesId)
        {
            if (_deferred.Value != null)
            {
                _deferred.Value.Add(seriesId);
                return;
            }

            UpdateFileStates(_workLinkRepository.GetSharingSeriesIds(seriesId));
        }

        private void RecalculateDeferred(HashSet<int> deferred)
        {
            var recalculated = new HashSet<int>();
            var changed = new List<Work>();

            foreach (var seriesId in deferred)
            {
                if (recalculated.Contains(seriesId))
                {
                    continue;
                }

                var seriesIds = _workLinkRepository.GetSharingSeriesIds(seriesId);
                changed.AddRange(UpdateFileStates(seriesIds));
                recalculated.UnionWith(seriesIds);
            }

            _eventAggregator.PublishEvent(new WorkFileStatesChangedEvent(recalculated.ToList(), changed));
        }

        private List<Work> UpdateFileStates(List<int> seriesIds)
        {
            var works = _workRepository.GetBySeriesIds(seriesIds).DistinctBy(w => w.Id).ToList();
            var bindings = _bindingRepository.GetBySeriesIds(seriesIds);
            var files = _mediaFileRepository.GetFilesBySeriesIds(seriesIds).ToDictionary(f => f.Id);
            var linked = _workFileWorkRepository.GetBySeriesIds(seriesIds)
                                                .Where(l => files.ContainsKey(l.WorkFileId))
                                                .GroupBy(l => l.WorkId)
                                                .ToDictionary(g => g.Key, g => g.Select(l => files[l.WorkFileId]).ToList());
            var direct = linked.Where(l => l.Value.GroupBy(f => f.SeriesId).Any(g => SplitChapterValidator.IsCompleteSet(g.ToList()))).Select(l => l.Key).ToHashSet();
            var children = bindings.ToLookup(b => b.ParentWorkId, b => b.ChildWorkId);

            var byDescendants = new Dictionary<int, bool>();
            var visitingDescendants = new HashSet<int>();
            var underCoveredParent = new HashSet<int>();
            var pending = new Stack<int>(direct.SelectMany(id => children[id]));

            while (pending.Count > 0)
            {
                var id = pending.Pop();

                if (underCoveredParent.Add(id))
                {
                    foreach (var child in children[id])
                    {
                        pending.Push(child);
                    }
                }
            }

            bool CoveredByParent(int workId) => underCoveredParent.Contains(workId);

            bool CoveredByChildren(int workId)
            {
                if (byDescendants.TryGetValue(workId, out var covered))
                {
                    return covered;
                }

                if (!visitingDescendants.Add(workId))
                {
                    return false;
                }

                var childIds = children[workId].ToList();
                covered = childIds.Count > 0 && childIds.All(Covered);
                visitingDescendants.Remove(workId);
                byDescendants[workId] = covered;

                return covered;
            }

            bool Covered(int workId) => direct.Contains(workId) || CoveredByParent(workId) || CoveredByChildren(workId);

            var byHeld = new Dictionary<int, bool>();
            var visitingHeld = new HashSet<int>();

            bool Held(int workId)
            {
                if (byHeld.TryGetValue(workId, out var held))
                {
                    return held;
                }

                if (Covered(workId))
                {
                    return true;
                }

                if (!visitingHeld.Add(workId))
                {
                    return false;
                }

                held = children[workId].Any(Held);
                visitingHeld.Remove(workId);
                byHeld[workId] = held;

                return held;
            }

            WorkFileState GetState(Work work)
            {
                if (direct.Contains(work.Id))
                {
                    return WorkFileState.Direct;
                }

                if (CoveredByParent(work.Id))
                {
                    return WorkFileState.Indirect;
                }

                if (CoveredByChildren(work.Id))
                {
                    return WorkFileState.Indirect;
                }

                if (linked.ContainsKey(work.Id))
                {
                    return WorkFileState.Partial;
                }

                return children[work.Id].Any(Held) ? WorkFileState.Partial : WorkFileState.Missing;
            }

            var changed = works.Where(w =>
            {
                var state = GetState(w);

                if (state == w.FileState)
                {
                    return false;
                }

                w.FileState = state;
                return true;
            }).ToList();

            _workRepository.SetFields(changed, w => w.FileState);

            _logger.Debug("Updated file state of {0} works for series {1}", changed.Count, string.Join(", ", seriesIds));

            return changed;
        }

        private sealed class DeferredRecalculation : IDisposable
        {
            private readonly WorkFileStateService _service;
            private readonly HashSet<int> _seriesIds;

            public DeferredRecalculation(WorkFileStateService service, HashSet<int> seriesIds)
            {
                _service = service;
                _seriesIds = seriesIds;
            }

            public void Dispose()
            {
                if (_seriesIds == null)
                {
                    return;
                }

                _service._deferred.Value = null;

                if (_seriesIds.Any())
                {
                    _service.RecalculateDeferred(_seriesIds);
                }
            }
        }
    }
}
