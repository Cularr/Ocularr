using System.Linq;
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
        private readonly IWorkLinkRepository _linkRepository;
        private readonly IWorkFileStateService _fileStateService;

        public WorkCleanupService(IWorkRepository workRepository,
                                  IWorkBindingRepository bindingRepository,
                                  IWorkCollectionRepository collectionRepository,
                                  IWorkCollectionMemberRepository memberRepository,
                                  IWorkLinkRepository linkRepository,
                                  IWorkFileStateService fileStateService)
        {
            _workRepository = workRepository;
            _bindingRepository = bindingRepository;
            _collectionRepository = collectionRepository;
            _memberRepository = memberRepository;
            _linkRepository = linkRepository;
            _fileStateService = fileStateService;
        }

        public void HandleAsync(SeriesDeletedEvent message)
        {
            var deletedIds = message.Series.Select(s => s.Id).ToHashSet();
            var survivors = message.Series
                .SelectMany(s => _linkRepository.GetSharingSeriesIds(s.Id))
                .Where(id => !deletedIds.Contains(id))
                .ToHashSet();

            foreach (var series in message.Series)
            {
                _memberRepository.DeleteBySeriesId(series.Id);
                _bindingRepository.DeleteBySeriesId(series.Id);
                _collectionRepository.DeleteBySeriesId(series.Id);
                _workRepository.DeleteBySeriesId(series.Id);
            }

            if (survivors.Any())
            {
                _fileStateService.Recalculate(survivors.First(), survivors.Skip(1));
            }
        }
    }
}
