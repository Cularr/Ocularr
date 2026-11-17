using System.Collections.Generic;
using System.Linq;

namespace NzbDrone.Core.Works
{
    public interface ISharedWorkNeighbourhood
    {
        SeriesWorks Load(int seriesId, SeriesWorks own, IEnumerable<Work> works);
    }

    public class SharedWorkNeighbourhood : ISharedWorkNeighbourhood
    {
        private readonly IWorkBindingRepository _bindingRepository;
        private readonly IWorkRepository _workRepository;

        public SharedWorkNeighbourhood(IWorkBindingRepository bindingRepository, IWorkRepository workRepository)
        {
            _bindingRepository = bindingRepository;
            _workRepository = workRepository;
        }

        public SeriesWorks Load(int seriesId, SeriesWorks own, IEnumerable<Work> works)
        {
            var related = own.GetRelatedIds(works);
            var bindings = new List<WorkBinding>();
            var pending = related.ToList();

            while (pending.Any())
            {
                var parents = _bindingRepository.GetByChildWorkIds(pending).Where(b => b.SeriesId != seriesId).ToList();
                bindings.AddRange(parents);
                pending = parents.Select(b => b.ParentWorkId).Where(related.Add).Distinct().ToList();
            }

            var expanded = new HashSet<int>();
            pending = related.Where(expanded.Add).ToList();

            while (pending.Any())
            {
                var children = _bindingRepository.GetByParentWorkIds(pending).Where(b => b.SeriesId != seriesId).ToList();
                bindings.AddRange(children);
                related.UnionWith(children.Select(b => b.ChildWorkId));
                pending = children.Select(b => b.ChildWorkId).Where(expanded.Add).ToList();
            }

            var seriesIds = bindings.Select(b => b.SeriesId).Distinct().ToList();

            var ownIds = own.Works.Select(w => w.Id).ToHashSet();
            var extraIds = related.Where(id => !ownIds.Contains(id)).ToList();
            var extra = extraIds.Any() && seriesIds.Any() ? _workRepository.GetBySeriesIds(seriesIds, extraIds) : new List<Work>();

            return new SeriesWorks
            {
                Works = own.Works.Concat(extra).DistinctBy(w => w.Id).ToList(),
                Collections = own.Collections,
                Members = own.Members,
                Bindings = own.Bindings.Concat(bindings.DistinctBy(b => b.Id)).ToList()
            };
        }
    }
}
