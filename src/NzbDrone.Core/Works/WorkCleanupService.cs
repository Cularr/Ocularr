using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Works
{
    public class WorkCleanupService : IHandleAsync<SeriesDeletedEvent>
    {
        private readonly IWorkRepository _workRepository;
        private readonly IWorkBindingRepository _bindingRepository;
        private readonly IWorkCollectionRepository _collectionRepository;
        private readonly IWorkCollectionMemberRepository _memberRepository;

        public WorkCleanupService(IWorkRepository workRepository,
                                  IWorkBindingRepository bindingRepository,
                                  IWorkCollectionRepository collectionRepository,
                                  IWorkCollectionMemberRepository memberRepository)
        {
            _workRepository = workRepository;
            _bindingRepository = bindingRepository;
            _collectionRepository = collectionRepository;
            _memberRepository = memberRepository;
        }

        public void HandleAsync(SeriesDeletedEvent message)
        {
            foreach (var series in message.Series)
            {
                _memberRepository.DeleteBySeriesId(series.Id);
                _bindingRepository.DeleteBySeriesId(series.Id);
                _collectionRepository.DeleteBySeriesId(series.Id);
                _workRepository.DeleteBySeriesId(series.Id);
            }
        }
    }
}
