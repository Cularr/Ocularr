using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Works
{
    public interface IWorkInheritanceService
    {
        void Inherit(int seriesId, List<Work> added, List<WorkBinding> newBindings);
    }

    public class WorkInheritanceService : IWorkInheritanceService
    {
        private readonly IWorkRepository _workRepository;
        private readonly IWorkBindingRepository _bindingRepository;

        public WorkInheritanceService(IWorkRepository workRepository, IWorkBindingRepository bindingRepository)
        {
            _workRepository = workRepository;
            _bindingRepository = bindingRepository;
        }

        public void Inherit(int seriesId, List<Work> added, List<WorkBinding> newBindings)
        {
            if (added.Empty() && newBindings.Empty())
            {
                return;
            }

            var stored = _workRepository.GetBySeriesId(seriesId).ToDictionary(w => w.Id);
            var bindings = _bindingRepository.GetBySeriesId(seriesId);
            var parents = bindings.ToLookup(b => b.ChildWorkId, b => b.ParentWorkId);
            var children = bindings.ToLookup(b => b.ParentWorkId, b => b.ChildWorkId);
            var rebound = newBindings.Where(b => stored.GetValueOrDefault(b.ParentWorkId) is { InEdition: true })
                .Select(b => stored.GetValueOrDefault(b.ChildWorkId))
                .Where(w => w != null);
            var chapters = added.Concat(rebound).Where(w => w.Kind != WorkKind.Volume).DistinctBy(w => w.Id).ToList();
            var partials = chapters.Where(w => w.Kind == WorkKind.PartialChapter).ToList();
            var changed = new List<Work>();

            foreach (var chapter in chapters.Except(partials).Where(w => Follow(w, WorkKind.Volume, parents, stored)))
            {
                changed.Add(chapter);
                partials.AddRange(children[chapter.Id].Select(id => stored.GetValueOrDefault(id))
                    .Where(p => p is { Kind: WorkKind.PartialChapter } && partials.All(w => w.Id != p.Id)));
            }

            changed.AddRange(partials.Where(w => Follow(w, WorkKind.Chapter, parents, stored)));

            _workRepository.SetMonitored(seriesId, changed.Where(w => w.Monitored).Select(w => w.Id), true);
            _workRepository.SetMonitored(seriesId, changed.Where(w => !w.Monitored).Select(w => w.Id), false);
        }

        private static bool Follow(Work work, WorkKind parentKind, ILookup<int, int> parents, Dictionary<int, Work> stored)
        {
            var selected = parents[work.Id].Select(id => stored.GetValueOrDefault(id)).Where(p => p is { InEdition: true } && p.Kind == parentKind).ToList();

            if (selected.Empty() || work.Monitored == selected.Any(p => p.Monitored))
            {
                return false;
            }

            work.Monitored = !work.Monitored;

            if (stored.TryGetValue(work.Id, out var storedWork))
            {
                storedWork.Monitored = work.Monitored;
            }

            return true;
        }
    }
}
