using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Comic
{
    public interface IChapterService
    {
        Chapter GetChapter(int id);
        List<Chapter> GetChapters(IEnumerable<int> ids);
        Chapter FindChapter(int seriesId, int volumeNumber, int chapterNumber);
        Chapter FindChapter(int seriesId, int absoluteChapterNumber);
        Chapter FindChapterByTitle(int seriesId, int volumeNumber, string releaseTitle);
        List<Chapter> FindChaptersBySceneNumbering(int seriesId, int volumeNumber, int chapterNumber);
        List<Chapter> FindChaptersBySceneNumbering(int seriesId, int sceneAbsoluteChapterNumber);
        Chapter FindChapter(int seriesId, string date, int? part);
        List<Chapter> GetChapterBySeries(int seriesId);
        List<Chapter> GetChaptersBySeries(List<int> seriesIds);
        List<Chapter> GetChaptersByVolume(int seriesId, int volumeNumber);
        List<Chapter> GetChaptersBySceneVolume(int seriesId, int sceneVolumeNumber);
        List<Chapter> ChaptersWithFiles(int seriesId);
        PagingSpec<Chapter> ChaptersWithoutFiles(PagingSpec<Chapter> pagingSpec, bool includeSpecials, HashSet<int> seriesTags = null);
        List<Chapter> GetChaptersByFileId(int chapterFileId);
        void UpdateChapter(Chapter chapter);
        void SetChapterMonitored(int chapterId, bool monitored);
        void SetMonitored(IEnumerable<int> ids, bool monitored);
        void UpdateChapters(List<Chapter> chapters);
        void UpdateLastSearchTime(List<Chapter> chapters);
        List<Chapter> ChaptersBetweenDates(DateTime start, DateTime end, bool includeUnmonitored, bool includeSpecials);
        void InsertMany(List<Chapter> chapters);
        void UpdateMany(List<Chapter> chapters);
        void DeleteMany(List<Chapter> chapters);
        void SetChapterMonitoredByVolume(int seriesId, int volumeNumber, bool monitored);
        List<int> SetChapterMonitoredBySeries(int seriesId, MonitorTypes monitor, int firstVolume, int lastVolume);
    }

    public class ChapterService : IChapterService,
                                  IHandle<ChapterFileDeletedEvent>,
                                  IHandle<ChapterFileAddedEvent>,
                                  IHandleAsync<SeriesDeletedEvent>,
                                  IHandleAsync<SeriesScannedEvent>
    {
        private readonly IChapterRepository _chapterRepository;
        private readonly IChapterFileChapterRepository _chapterFileChapterRepository;
        private readonly IConfigService _configService;
        private readonly ICached<HashSet<int>> _cache;
        private readonly Logger _logger;

        public ChapterService(IChapterRepository chapterRepository,
                              IChapterFileChapterRepository chapterFileChapterRepository,
                              IConfigService configService,
                              ICacheManager cacheManager,
                              Logger logger)
        {
            _chapterRepository = chapterRepository;
            _chapterFileChapterRepository = chapterFileChapterRepository;
            _configService = configService;
            _cache = cacheManager.GetCache<HashSet<int>>(GetType());
            _logger = logger;
        }

        public Chapter GetChapter(int id)
        {
            return _chapterRepository.Get(id);
        }

        public List<Chapter> GetChapters(IEnumerable<int> ids)
        {
            return _chapterRepository.Get(ids).ToList();
        }

        public Chapter FindChapter(int seriesId, int volumeNumber, int chapterNumber)
        {
            return _chapterRepository.Find(seriesId, volumeNumber, chapterNumber);
        }

        public Chapter FindChapter(int seriesId, int absoluteChapterNumber)
        {
            return _chapterRepository.Find(seriesId, absoluteChapterNumber);
        }

        public List<Chapter> FindChaptersBySceneNumbering(int seriesId, int volumeNumber, int chapterNumber)
        {
            return _chapterRepository.FindChaptersBySceneNumbering(seriesId, volumeNumber, chapterNumber);
        }

        public List<Chapter> FindChaptersBySceneNumbering(int seriesId, int sceneAbsoluteChapterNumber)
        {
            return _chapterRepository.FindChaptersBySceneNumbering(seriesId, sceneAbsoluteChapterNumber);
        }

        public Chapter FindChapter(int seriesId, string date, int? part)
        {
            return FindOneByReleaseDate(seriesId, date, part);
        }

        public List<Chapter> GetChapterBySeries(int seriesId)
        {
            return _chapterRepository.GetChapters(seriesId).ToList();
        }

        public List<Chapter> GetChaptersBySeries(List<int> seriesIds)
        {
            return _chapterRepository.GetChaptersBySeriesIds(seriesIds).ToList();
        }

        public List<Chapter> GetChaptersByVolume(int seriesId, int volumeNumber)
        {
            return _chapterRepository.GetChapters(seriesId, volumeNumber);
        }

        public List<Chapter> GetChaptersBySceneVolume(int seriesId, int sceneVolumeNumber)
        {
            return _chapterRepository.GetChaptersBySceneVolume(seriesId, sceneVolumeNumber);
        }

        public Chapter FindChapterByTitle(int seriesId, int volumeNumber, string releaseTitle)
        {
            // TODO: can replace this search mechanism with something smarter/faster/better
            var normalizedReleaseTitle = Parser.Parser.NormalizeChapterTitle(releaseTitle);
            var cleanNormalizedReleaseTitle = Parser.Parser.CleanSeriesTitle(normalizedReleaseTitle);
            var chapters = _chapterRepository.GetChapters(seriesId, volumeNumber);

            var possibleMatches = chapters.SelectMany(
                chapter => new[]
                {
                    new
                    {
                        Position = normalizedReleaseTitle.IndexOf(Parser.Parser.NormalizeChapterTitle(chapter.Title), StringComparison.CurrentCultureIgnoreCase),
                        Length = Parser.Parser.NormalizeChapterTitle(chapter.Title).Length,
                        Chapter = chapter
                    },
                    new
                    {
                        Position = cleanNormalizedReleaseTitle.IndexOf(Parser.Parser.CleanSeriesTitle(Parser.Parser.NormalizeChapterTitle(chapter.Title)), StringComparison.CurrentCultureIgnoreCase),
                        Length = Parser.Parser.NormalizeChapterTitle(chapter.Title).Length,
                        Chapter = chapter
                    }
                });

            var matches = possibleMatches
                                .Where(e => e.Chapter.Title.Length > 0 && e.Position >= 0)
                                .OrderBy(e => e.Position)
                                .ThenByDescending(e => e.Length)
                                .ToList();

            if (matches.Any())
            {
                return matches.First().Chapter;
            }

            return null;
        }

        public List<Chapter> ChaptersWithFiles(int seriesId)
        {
            return _chapterRepository.ChaptersWithFiles(seriesId);
        }

        public PagingSpec<Chapter> ChaptersWithoutFiles(PagingSpec<Chapter> pagingSpec, bool includeSpecials, HashSet<int> seriesTags = null)
        {
            return _chapterRepository.ChaptersWithoutFiles(pagingSpec, includeSpecials, seriesTags);
        }

        public List<Chapter> GetChaptersByFileId(int chapterFileId)
        {
            return _chapterRepository.GetChapterByFileId(chapterFileId);
        }

        public void UpdateChapter(Chapter chapter)
        {
            _chapterRepository.Update(chapter);
        }

        public void SetChapterMonitored(int chapterId, bool monitored)
        {
            var chapter = _chapterRepository.Get(chapterId);
            _chapterRepository.SetMonitoredFlat(chapter, monitored);

            _logger.Debug("Monitored flag for Chapter:{0} was set to {1}", chapterId, monitored);
        }

        public void SetMonitored(IEnumerable<int> ids, bool monitored)
        {
            _chapterRepository.SetMonitored(ids, monitored);
        }

        public void SetChapterMonitoredByVolume(int seriesId, int volumeNumber, bool monitored)
        {
            _chapterRepository.SetMonitoredByVolume(seriesId, volumeNumber, monitored);
        }

        public List<int> SetChapterMonitoredBySeries(int seriesId, MonitorTypes monitor, int firstVolume, int lastVolume)
        {
            return _chapterRepository.SetMonitored(seriesId, monitor, firstVolume, lastVolume);
        }

        public void UpdateChapters(List<Chapter> chapters)
        {
            _chapterRepository.UpdateMany(chapters);
        }

        public void UpdateLastSearchTime(List<Chapter> chapters)
        {
            _chapterRepository.SetFields(chapters, e => e.LastSearchTime);
        }

        public List<Chapter> ChaptersBetweenDates(DateTime start, DateTime end, bool includeUnmonitored, bool includeSpecials)
        {
            var chapters = _chapterRepository.ChaptersBetweenDates(start.ToUniversalTime(), end.ToUniversalTime(), includeUnmonitored, includeSpecials);

            return chapters;
        }

        public void InsertMany(List<Chapter> chapters)
        {
            _chapterRepository.InsertMany(chapters);
        }

        public void UpdateMany(List<Chapter> chapters)
        {
            _chapterRepository.UpdateMany(chapters);
        }

        public void DeleteMany(List<Chapter> chapters)
        {
            _chapterRepository.DeleteMany(chapters);
        }

        private Chapter FindOneByReleaseDate(int seriesId, string date, int? part)
        {
            var chapters = _chapterRepository.Find(seriesId, date);

            if (!chapters.Any())
            {
                return null;
            }

            if (chapters.Count == 1)
            {
                return chapters.First();
            }

            _logger.Debug("Multiple chapters with the same air date were found, will exclude specials");

            var regularChapters = chapters.Where(e => e.VolumeNumber > 0).ToList();

            if (regularChapters.Count == 1 && !part.HasValue)
            {
                _logger.Debug("Left with one chapter after excluding specials");
                return regularChapters.First();
            }
            else if (part.HasValue && part.Value <= regularChapters.Count)
            {
                var sortedChapters = regularChapters.OrderBy(e => e.VolumeNumber)
                                                               .ThenBy(e => e.ChapterNumber)
                                                                .ToList();

                return sortedChapters[part.Value - 1];
            }

            throw new InvalidOperationException($"Multiple chapters with the same air date found. Date: {date}");
        }

        public void Handle(ChapterFileDeletedEvent message)
        {
            var chapterFile = message.ChapterFile;

            _chapterFileChapterRepository.DeleteByChapterFileId(chapterFile.Id);

            foreach (var chapter in GetChaptersByFileId(chapterFile.Id))
            {
                _logger.Debug("Detaching chapter {0} from file.", chapter.Id);

                var unmonitorChapters = _configService.AutoUnmonitorPreviouslyDownloadedChapters;

                var unmonitorForReason = message.Reason != DeleteMediaFileReason.Upgrade &&
                                         message.Reason != DeleteMediaFileReason.ManualOverride &&
                                         message.Reason != DeleteMediaFileReason.MissingFromDisk;

                // If chapter is being unlinked because it's missing from disk store it for
                if (message.Reason == DeleteMediaFileReason.MissingFromDisk && unmonitorChapters)
                {
                    lock (_cache)
                    {
                        var ids = _cache.Get(chapter.SeriesId.ToString(), () => new HashSet<int>());

                        ids.Add(chapter.Id);
                    }
                }

                _chapterRepository.ClearFileId(chapter, unmonitorForReason && unmonitorChapters);
            }
        }

        public void Handle(ChapterFileAddedEvent message)
        {
            var chapterFile = message.ChapterFile;
            var chapters = chapterFile.Chapters.Value;

            if (chapterFile.IsSplitPart)
            {
                var chapterIds = chapters.Select(c => c.Id).ToList();
                _chapterFileChapterRepository.SetChapterFileChapters(chapterFile.Id, chapterIds);

                foreach (var chapter in chapters)
                {
                    if (chapter.ChapterFileId == 0)
                    {
                        _chapterRepository.SetFileId(chapter, chapterFile.Id);
                    }

                    lock (_cache)
                    {
                        var ids = _cache.Find(chapter.SeriesId.ToString());
                        ids?.Remove(chapter.Id);
                    }

                    _logger.Debug("Linking split part [{0}] (Part {1}/{2}) > [{3}]",
                        chapterFile.RelativePath,
                        chapterFile.SplitPart,
                        chapterFile.SplitTotal,
                        chapter);
                }
            }
            else
            {
                foreach (var chapter in chapters)
                {
                    _chapterRepository.SetFileId(chapter, chapterFile.Id);

                    lock (_cache)
                    {
                        var ids = _cache.Find(chapter.SeriesId.ToString());
                        ids?.Remove(chapter.Id);
                    }

                    _logger.Debug("Linking [{0}] > [{1}]", chapterFile.RelativePath, chapter);
                }
            }
        }

        public void HandleAsync(SeriesDeletedEvent message)
        {
            var chapters = _chapterRepository.GetChaptersBySeriesIds(message.Series.Select(s => s.Id).ToList());
            _chapterRepository.DeleteMany(chapters);
        }

        public void HandleAsync(SeriesScannedEvent message)
        {
            lock (_cache)
            {
                var ids = _cache.Find(message.Series.Id.ToString());

                if (ids?.Any() == true)
                {
                    _chapterRepository.SetMonitored(ids, false);
                }

                _cache.Remove(message.Series.Id.ToString());
            }
        }
    }
}
