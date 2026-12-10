using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Works
{
    public class FileStateGraph
    {
        private readonly Dictionary<int, List<WorkFile>> _linked;
        private readonly HashSet<int> _direct;
        private readonly HashSet<int> _volumeIds;
        private readonly HashSet<int> _underCoveredParent;
        private readonly ILookup<int, int> _fileVolumes;
        private readonly ILookup<int, int> _editions;
        private readonly HashSet<int> _monitoredEditions;
        private readonly ILookup<int, int> _children;
        private readonly ILookup<int, int> _parents;
        private readonly Dictionary<CoverKey, bool> _byChildren = new();
        private readonly Dictionary<CoverKey, bool> _byParent = new();
        private readonly Dictionary<CoverKey, bool> _byHeld = new();
        private readonly HashSet<CoverKey> _visitingChildren = new();
        private readonly HashSet<CoverKey> _visitingParent = new();
        private readonly HashSet<CoverKey> _visitingHeld = new();

        public FileStateGraph(List<Work> works, List<WorkBinding> bindings, List<WorkFileWork> links, Dictionary<int, WorkFile> files, List<WorkCollectionMember> members, HashSet<int> monitoredEditions)
        {
            var known = links.Where(l => files.ContainsKey(l.WorkFileId)).ToList();

            _linked = known.GroupBy(l => l.WorkId).ToDictionary(g => g.Key, g => g.Select(l => files[l.WorkFileId]).ToList());
            _direct = _linked.Where(l => IsComplete(l.Value)).Select(l => l.Key).ToHashSet();
            _volumeIds = works.Where(w => w.Kind == WorkKind.Volume).Select(w => w.Id).ToHashSet();
            _fileVolumes = known.Where(l => _volumeIds.Contains(l.WorkId)).ToLookup(l => l.WorkFileId, l => l.WorkId);
            _editions = members.ToLookup(m => m.WorkId, m => m.CollectionId);
            _monitoredEditions = monitoredEditions;
            _children = bindings.ToLookup(b => b.ParentWorkId, b => b.ChildWorkId);
            _parents = bindings.ToLookup(b => b.ChildWorkId, b => b.ParentWorkId);
            _underCoveredParent = Below(_direct);
        }

        public WorkFileState GetState(Work work)
        {
            if (_direct.Contains(work.Id))
            {
                return WorkFileState.Direct;
            }

            if (_underCoveredParent.Contains(work.Id))
            {
                return WorkFileState.Indirect;
            }

            var context = ContextOf(work.Id, null);

            if (CoveredByChildren(context, work.Id))
            {
                return WorkFileState.Indirect;
            }

            if (_linked.ContainsKey(work.Id))
            {
                return WorkFileState.Partial;
            }

            return _children[work.Id].Any(c => Held(context, c)) ? WorkFileState.Partial : WorkFileState.Missing;
        }

        private static bool IsComplete(IEnumerable<WorkFile> workFiles)
        {
            return workFiles.GroupBy(f => f.SeriesId).Any(g => SplitChapterValidator.IsCompleteSet(g.ToList()));
        }

        private static bool Memo(Dictionary<CoverKey, bool> memo, HashSet<CoverKey> visiting, CoverKey key, Func<bool> compute)
        {
            if (memo.TryGetValue(key, out var value))
            {
                return value;
            }

            if (!visiting.Add(key))
            {
                return false;
            }

            value = compute();
            visiting.Remove(key);
            memo[key] = value;

            return value;
        }

        private HashSet<int> Below(IEnumerable<int> parentIds)
        {
            var below = new HashSet<int>();
            var pending = new Stack<int>(parentIds.SelectMany(id => _children[id]));

            while (pending.Count > 0)
            {
                var id = pending.Pop();

                if (below.Add(id))
                {
                    foreach (var child in _children[id])
                    {
                        pending.Push(child);
                    }
                }
            }

            return below;
        }

        private int? ContextOf(int workId, int? context)
        {
            return _volumeIds.Contains(workId) ? workId : context;
        }

        private bool CountsFor(int volumeId, int? context)
        {
            return !context.HasValue || volumeId == context.Value || _editions[volumeId].Intersect(_editions[context.Value]).Any() ||
                   (_editions[volumeId].Any() && !_editions[volumeId].Any(_monitoredEditions.Contains));
        }

        private bool DirectFor(int workId, int? context)
        {
            return _linked.TryGetValue(workId, out var workFiles) && IsComplete(workFiles.Where(f => _fileVolumes[f.Id].All(v => v == workId || CountsFor(v, context))));
        }

        private bool CoveredFor(int? context, int workId)
        {
            return DirectFor(workId, context) || CoveredByParentFor(context, workId) || CoveredByChildren(ContextOf(workId, context), workId);
        }

        private bool CoveredByParentFor(int? context, int workId)
        {
            return Memo(_byParent, _visitingParent, new CoverKey(context, workId), () =>
                _parents[workId].Any(p => (!_volumeIds.Contains(p) || CountsFor(p, context)) && (DirectFor(p, context) || CoveredByParentFor(context, p))));
        }

        private bool CoveredByChildren(int? context, int workId)
        {
            return Memo(_byChildren, _visitingChildren, new CoverKey(context, workId), () =>
            {
                var childIds = _children[workId].ToList();

                return childIds.Count > 0 && childIds.All(c => CoveredFor(context, c));
            });
        }

        private bool Held(int? context, int workId)
        {
            return Memo(_byHeld, _visitingHeld, new CoverKey(context, workId), () =>
                CoveredFor(context, workId) || _children[workId].Any(c => Held(ContextOf(workId, context), c)));
        }

        private sealed record CoverKey(int? Context, int WorkId);
    }
}
