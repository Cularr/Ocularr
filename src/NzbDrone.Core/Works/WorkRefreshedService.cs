using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works.Events;

namespace NzbDrone.Core.Works
{
    public interface IWorkRefreshedService
    {
        void Search(Series series);
    }

    public class WorkRefreshedService : IWorkRefreshedService, IHandle<WorkInfoRefreshedEvent>
    {
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IWorkService _workService;
        private readonly Logger _logger;
        private readonly ICached<List<int>> _searchCache;

        public WorkRefreshedService(ICacheManager cacheManager,
                                    IManageCommandQueue commandQueueManager,
                                    IWorkService workService,
                                    Logger logger)
        {
            _commandQueueManager = commandQueueManager;
            _workService = workService;
            _logger = logger;
            _searchCache = cacheManager.GetCache<List<int>>(GetType());
        }

        public void Search(Series series)
        {
            var previouslyReleased = _searchCache.Find(series.Id.ToString());

            if (previouslyReleased != null && previouslyReleased.Any())
            {
                var missing = _workService.GetWorks(series.Id, previouslyReleased).Where(w => !w.HasFile).ToList();

                if (missing.Any())
                {
                    _logger.Info("Searching for {MissingCount} works from '{SeriesTitle}' that were recently added", missing.Count, series.Title);
                    _commandQueueManager.Push(new ChapterSearchCommand(missing.Select(w => w.Id).ToList()) { SeriesId = series.Id });
                }
            }

            _searchCache.Remove(series.Id.ToString());
        }

        public void Handle(WorkInfoRefreshedEvent message)
        {
            if (message.Series.AddOptions != null)
            {
                return;
            }

            if (!message.Series.Monitored)
            {
                _logger.Debug("Series is not monitored");
                return;
            }

            var previouslyReleased = message.Added.Where(w =>
                    w.ReleaseDateUtc.HasValue &&
                    w.ReleaseDateUtc.Value.Between(DateTime.UtcNow.AddDays(-14), DateTime.UtcNow.AddDays(1)) &&
                    w.Monitored)
                .Select(w => w.Id)
                .ToList();

            if (previouslyReleased.Empty())
            {
                _logger.Debug("Newly added works all release in the future");
                return;
            }

            _searchCache.Set(message.Series.Id.ToString(), previouslyReleased.Distinct().ToList());
        }
    }
}
