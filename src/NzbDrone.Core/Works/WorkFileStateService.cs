using System.Linq;
using NLog;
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
        private readonly Logger _logger;

        public WorkFileStateService(IWorkRepository workRepository,
                                    IWorkBindingRepository bindingRepository,
                                    IWorkFileWorkRepository workFileWorkRepository,
                                    Logger logger)
        {
            _workRepository = workRepository;
            _bindingRepository = bindingRepository;
            _workFileWorkRepository = workFileWorkRepository;
            _logger = logger;
        }

        public void Recalculate(int seriesId)
        {
            var works = _workRepository.GetBySeriesId(seriesId);
            var bindings = _bindingRepository.GetBySeriesId(seriesId);
            var direct = _workFileWorkRepository.GetBySeriesId(seriesId).Select(l => l.WorkId).ToHashSet();
            var parents = bindings.ToLookup(b => b.ChildWorkId, b => b.ParentWorkId);
            var children = bindings.ToLookup(b => b.ParentWorkId, b => b.ChildWorkId);

            bool CoveredByParent(int workId) => parents[workId].Any(direct.Contains);
            bool Covered(int workId) => direct.Contains(workId) || CoveredByParent(workId);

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

                var childIds = children[work.Id].ToList();
                var coveredChildren = childIds.Count(Covered);

                if (childIds.Count > 0 && coveredChildren == childIds.Count)
                {
                    return WorkFileState.Indirect;
                }

                return coveredChildren > 0 ? WorkFileState.Partial : WorkFileState.Missing;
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
