using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Comic
{
    public interface IChapterRefreshedService
    {
        void Search(Series series);
    }

    public class ChapterRefreshedService : IChapterRefreshedService, IHandle<ChapterInfoRefreshedEvent>
    {
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IChapterService _chapterService;
        private readonly Logger _logger;
        private readonly ICached<List<int>> _searchCache;

        public ChapterRefreshedService(ICacheManager cacheManager,
                                   IManageCommandQueue commandQueueManager,
                                   IChapterService chapterService,
                                   Logger logger)
        {
            _commandQueueManager = commandQueueManager;
            _chapterService = chapterService;
            _logger = logger;
            _searchCache = cacheManager.GetCache<List<int>>(GetType());
        }

        public void Search(Series series)
        {
            var previouslyReleased = _searchCache.Find(series.Id.ToString());

            if (previouslyReleased != null && previouslyReleased.Any())
            {
                var missing = previouslyReleased.Select(e => _chapterService.GetChapter(e)).Where(e => !e.HasFile).ToList();

                if (missing.Any())
                {
                    _logger.Info("Searching for {MissingCount} chapters from '{SeriesTitle}' that were recently added or had absolute chapter number added", missing.Count, series.Title);
                    _commandQueueManager.Push(new ChapterSearchCommand(missing.Select(e => e.Id).ToList()));
                }
            }

            _searchCache.Remove(series.Id.ToString());
        }

        public void Handle(ChapterInfoRefreshedEvent message)
        {
            if (message.Series.AddOptions == null)
            {
                var toSearch = new List<int>();

                if (!message.Series.Monitored)
                {
                    _logger.Debug("Series is not monitored");
                    return;
                }

                var previouslyReleased = message.Added.Where(a =>
                        a.ReleaseDateUtc.HasValue &&
                        a.ReleaseDateUtc.Value.Between(DateTime.UtcNow.AddDays(-14), DateTime.UtcNow.AddDays(1)) &&
                        a.Monitored)
                    .Select(e => e.Id)
                    .ToList();

                if (previouslyReleased.Empty())
                {
                    _logger.Debug("Newly added chapters all air in the future");
                }

                toSearch.AddRange(previouslyReleased);

                var absoluteChapterNumberAdded = message.Updated.Where(a =>
                        a.AbsoluteChapterNumberAdded &&
                        a.ReleaseDateUtc.HasValue &&
                        a.ReleaseDateUtc.Value.Between(DateTime.UtcNow.AddDays(-14), DateTime.UtcNow.AddDays(1)) &&
                        a.Monitored)
                    .Select(e => e.Id)
                    .ToList();

                if (absoluteChapterNumberAdded.Empty())
                {
                    _logger.Debug("No updated chapters recently released and had absolute chapter number added");
                }

                toSearch.AddRange(absoluteChapterNumberAdded);

                if (toSearch.Any())
                {
                    _searchCache.Set(message.Series.Id.ToString(), toSearch.Distinct().ToList());
                }
            }
        }
    }
}
