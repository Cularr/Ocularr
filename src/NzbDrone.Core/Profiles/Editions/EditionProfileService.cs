using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Commands;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.RootFolders;

namespace NzbDrone.Core.Profiles.Editions
{
    public interface IEditionProfileService
    {
        EditionProfile Add(EditionProfile profile);
        void Update(EditionProfile profile);
        void Delete(int id);
        List<EditionProfile> All();
        EditionProfile Get(int id);
        EditionProfile GetOrDefault(int id);
        bool Exists(int id);
    }

    public class EditionProfileService : IEditionProfileService, IHandle<ApplicationStartedEvent>
    {
        private readonly IEditionProfileRepository _editionProfileRepository;
        private readonly ISeriesService _seriesService;
        private readonly IImportListFactory _importListFactory;
        private readonly IRootFolderRepository _rootFolderRepository;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly Logger _logger;

        public EditionProfileService(IEditionProfileRepository editionProfileRepository,
                                     ISeriesService seriesService,
                                     IImportListFactory importListFactory,
                                     IRootFolderRepository rootFolderRepository,
                                     IManageCommandQueue commandQueueManager,
                                     Logger logger)
        {
            _editionProfileRepository = editionProfileRepository;
            _seriesService = seriesService;
            _importListFactory = importListFactory;
            _rootFolderRepository = rootFolderRepository;
            _commandQueueManager = commandQueueManager;
            _logger = logger;
        }

        public EditionProfile Add(EditionProfile profile)
        {
            return _editionProfileRepository.Insert(profile);
        }

        public void Update(EditionProfile profile)
        {
            _editionProfileRepository.Update(profile);
            _commandQueueManager.Push(new ApplyEditionProfileCommand(profile.Id));
        }

        public void Delete(int id)
        {
            if (_seriesService.GetAllSeries().Any(c => c.EditionProfileId == id) || _importListFactory.All().Any(c => c.EditionProfileId == id) || _rootFolderRepository.All().Any(c => c.DefaultEditionProfileId == id))
            {
                var profile = _editionProfileRepository.Get(id);
                throw new EditionProfileInUseException(profile.Name);
            }

            _editionProfileRepository.Delete(id);
        }

        public List<EditionProfile> All()
        {
            return _editionProfileRepository.All().ToList();
        }

        public EditionProfile Get(int id)
        {
            return _editionProfileRepository.Get(id);
        }

        public EditionProfile GetOrDefault(int id)
        {
            var profiles = All();

            return profiles.FirstOrDefault(p => p.Id == id) ?? profiles.MinBy(p => p.Id) ?? new EditionProfile();
        }

        public bool Exists(int id)
        {
            return _editionProfileRepository.Exists(id);
        }

        public void Handle(ApplicationStartedEvent message)
        {
            if (All().Any())
            {
                return;
            }

            _logger.Info("Setting up default edition profile");

            Add(new EditionProfile { Name = "Default" });
        }
    }
}
