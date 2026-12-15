using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works;
using NzbDrone.Core.Works.Events;

namespace NzbDrone.Core.CustomFormats
{
    public interface IEditionReleaseGroupService
    {
        string GetReleaseGroup(Series series, IEnumerable<int> workIds, EditionReleaseGroupMode mode);
    }

    public class EditionReleaseGroupService : IEditionReleaseGroupService,
                                              IHandle<WorkFileAddedEvent>,
                                              IHandle<WorkFileDeletedEvent>,
                                              IHandle<WorkFileStatesChangedEvent>,
                                              IHandle<SeriesRefreshCompleteEvent>
    {
        private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(1);

        private readonly IMediaFileRepository _mediaFileRepository;
        private readonly IWorkEditionService _workEditionService;
        private readonly IWorkService _workService;
        private readonly ICached<string> _cache;
        private readonly ICached<SeriesWorks> _seriesWorksCache;

        public EditionReleaseGroupService(IMediaFileRepository mediaFileRepository, IWorkEditionService workEditionService, IWorkService workService, ICacheManager cacheManager)
        {
            _mediaFileRepository = mediaFileRepository;
            _workEditionService = workEditionService;
            _workService = workService;
            _cache = cacheManager.GetCache<string>(GetType());
            _seriesWorksCache = cacheManager.GetCache<SeriesWorks>(GetType(), "seriesWorks");
        }

        public string GetReleaseGroup(Series series, IEnumerable<int> workIds, EditionReleaseGroupMode mode)
        {
            var seriesWorks = _seriesWorksCache.Get(series.Id.ToString(), () => _workService.GetSeriesWorks(series.Id), CacheLifetime);
            var edition = _workEditionService.GetEdition(series, seriesWorks, workIds);

            if (edition == null)
            {
                return null;
            }

            return _cache.Get($"{series.Id}-{edition.Id}-{mode}", () => FindReleaseGroup(series.Id, seriesWorks, edition.Id, mode), CacheLifetime);
        }

        public void Handle(WorkFileAddedEvent message)
        {
            Clear();
        }

        public void Handle(WorkFileDeletedEvent message)
        {
            Clear();
        }

        public void Handle(WorkFileStatesChangedEvent message)
        {
            Clear();
        }

        public void Handle(SeriesRefreshCompleteEvent message)
        {
            Clear();
        }

        private void Clear()
        {
            _cache.Clear();
            _seriesWorksCache.Clear();
        }

        private string FindReleaseGroup(int seriesId, SeriesWorks seriesWorks, int editionId, EditionReleaseGroupMode mode)
        {
            var workIds = seriesWorks.GetMemberIds(editionId).ToList();
            var files = _mediaFileRepository.GetFilesByWorks(workIds)
                                            .DistinctBy(f => f.Id)
                                            .Where(f => f.SeriesId == seriesId && f.ReleaseGroup.IsNotNullOrWhiteSpace())
                                            .ToList();

            if (mode == EditionReleaseGroupMode.LastUsed)
            {
                return files.MaxBy(f => f.DateAdded)?.ReleaseGroup;
            }

            return files.GroupBy(f => f.ReleaseGroup, StringComparer.OrdinalIgnoreCase)
                        .OrderByDescending(g => g.Count())
                        .ThenByDescending(g => g.Max(f => f.DateAdded))
                        .FirstOrDefault()?
                        .First()
                        .ReleaseGroup;
        }
    }
}
