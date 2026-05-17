using System.Collections.Generic;
using System.Linq;

namespace NzbDrone.Core.Works
{
    public interface IWorkService
    {
        Work GetWork(int workId);
        List<Work> GetWorks(IEnumerable<int> workIds);
        List<Work> GetWorksBySeries(int seriesId);
        SeriesWorks GetSeriesWorks(int seriesId);
    }

    public class WorkService : IWorkService
    {
        private readonly IWorkRepository _workRepository;
        private readonly IWorkCollectionRepository _collectionRepository;
        private readonly IWorkCollectionMemberRepository _memberRepository;
        private readonly IWorkBindingRepository _bindingRepository;

        public WorkService(IWorkRepository workRepository,
                           IWorkCollectionRepository collectionRepository,
                           IWorkCollectionMemberRepository memberRepository,
                           IWorkBindingRepository bindingRepository)
        {
            _workRepository = workRepository;
            _collectionRepository = collectionRepository;
            _memberRepository = memberRepository;
            _bindingRepository = bindingRepository;
        }

        public Work GetWork(int workId)
        {
            return _workRepository.Get(workId);
        }

        public List<Work> GetWorks(IEnumerable<int> workIds)
        {
            return _workRepository.Get(workIds).ToList();
        }

        public List<Work> GetWorksBySeries(int seriesId)
        {
            return _workRepository.GetBySeriesId(seriesId);
        }

        public SeriesWorks GetSeriesWorks(int seriesId)
        {
            return new SeriesWorks
            {
                Works = _workRepository.GetBySeriesId(seriesId),
                Collections = _collectionRepository.GetBySeriesId(seriesId),
                Members = _memberRepository.GetBySeriesId(seriesId),
                Bindings = _bindingRepository.GetBySeriesId(seriesId)
            };
        }
    }
}
