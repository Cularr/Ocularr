using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Works
{
    public interface IWorkFileStateService
    {
        void Recalculate(int seriesId);
    }

    public class WorkFileStateService : IWorkFileStateService
    {
        private readonly IWorkRepository _workRepository;
        private readonly IWorkBindingRepository _bindingRepository;
        private readonly IWorkFileWorkRepository _workFileWorkRepository;
        private readonly IMediaFileRepository _mediaFileRepository;
        private readonly Logger _logger;

        public WorkFileStateService(IWorkRepository workRepository,
                                    IWorkBindingRepository bindingRepository,
                                    IWorkFileWorkRepository workFileWorkRepository,
                                    IMediaFileRepository mediaFileRepository,
                                    Logger logger)
        {
            _workRepository = workRepository;
            _bindingRepository = bindingRepository;
            _workFileWorkRepository = workFileWorkRepository;
            _mediaFileRepository = mediaFileRepository;
            _logger = logger;
        }

        public void Recalculate(int seriesId)
        {
            var works = _workRepository.GetBySeriesId(seriesId);
            var bindings = _bindingRepository.GetBySeriesId(seriesId);
            var files = _mediaFileRepository.GetFilesBySeries(seriesId).ToDictionary(f => f.Id);
            var linked = _workFileWorkRepository.GetBySeriesId(seriesId)
                                                .Where(l => files.ContainsKey(l.WorkFileId))
                                                .GroupBy(l => l.WorkId)
                                                .ToDictionary(g => g.Key, g => g.Select(l => files[l.WorkFileId]).ToList());
            var direct = linked.Where(l => SplitChapterValidator.IsCompleteSet(l.Value)).Select(l => l.Key).ToHashSet();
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

            var visitingHeld = new HashSet<int>();

            bool Held(int workId)
            {
                if (Covered(workId))
                {
                    return true;
                }

                if (!visitingHeld.Add(workId))
                {
                    return false;
                }

                var held = children[workId].Any(Held);
                visitingHeld.Remove(workId);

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

            _logger.Debug("Updated file state of {0} works for series {1}", changed.Count, seriesId);
        }
    }
}
