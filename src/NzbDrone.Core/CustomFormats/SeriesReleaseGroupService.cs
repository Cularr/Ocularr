using System;
using System.Linq;
using NzbDrone.Common.Cache;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.CustomFormats
{
    public interface ISeriesReleaseGroupService
    {
        string GetReleaseGroup(int seriesId);
    }

    public class SeriesReleaseGroupService : ISeriesReleaseGroupService,
                                             IHandle<WorkFileAddedEvent>,
                                             IHandle<WorkFileDeletedEvent>
    {
        private readonly IMediaFileRepository _mediaFileRepository;
        private readonly ICached<string> _cache;

        public SeriesReleaseGroupService(IMediaFileRepository mediaFileRepository, ICacheManager cacheManager)
        {
            _mediaFileRepository = mediaFileRepository;
            _cache = cacheManager.GetCache<string>(GetType());
        }

        public string GetReleaseGroup(int seriesId)
        {
            return _cache.Get(seriesId.ToString(), () => FindReleaseGroup(seriesId), TimeSpan.FromMinutes(1));
        }

        public void Handle(WorkFileAddedEvent message)
        {
            _cache.Remove(message.WorkFile.SeriesId.ToString());
        }

        public void Handle(WorkFileDeletedEvent message)
        {
            _cache.Remove(message.WorkFile.SeriesId.ToString());
        }

        private string FindReleaseGroup(int seriesId)
        {
            return _mediaFileRepository.GetFilesBySeries(seriesId)
                .MaxBy(f => f.DateAdded)?
                .ReleaseGroup;
        }
    }
}
