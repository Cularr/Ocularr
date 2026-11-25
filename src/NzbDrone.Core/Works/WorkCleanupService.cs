using System.Linq;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.MediaFiles;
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
        private readonly IWorkTitleService _titleService;
        private readonly IComicTagService _comicTagService;

        public WorkCleanupService(IWorkRepository workRepository,
                                  IWorkBindingRepository bindingRepository,
                                  IWorkCollectionRepository collectionRepository,
                                  IWorkCollectionMemberRepository memberRepository,
                                  IWorkLinkRepository linkRepository,
                                  IWorkFileStateService fileStateService,
                                  IWorkTitleService titleService,
                                  IComicTagService comicTagService)
        {
            _workRepository = workRepository;
            _bindingRepository = bindingRepository;
            _collectionRepository = collectionRepository;
            _memberRepository = memberRepository;
            _linkRepository = linkRepository;
            _fileStateService = fileStateService;
            _titleService = titleService;
            _comicTagService = comicTagService;
        }

        public void HandleAsync(SeriesDeletedEvent message)
        {
            var deletedIds = message.Series.Select(s => s.Id).ToHashSet();
            var survivors = message.Series
                .SelectMany(s => _linkRepository.GetSharingSeriesIds(s.Id))
                .Where(id => !deletedIds.Contains(id))
                .ToHashSet();
            var linkedWorks = message.Series
                .SelectMany(s => _workRepository.GetBySeriesId(s.Id))
                .Select(w => w.ForeignWorkId)
                .ToList();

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

                var works = _workRepository.FindByForeignWorkIds(linkedWorks);
                _titleService.UpdateTitles(works.Select(w => w.Id));
                _comicTagService.SyncTags(works);
            }
        }
    }
}
