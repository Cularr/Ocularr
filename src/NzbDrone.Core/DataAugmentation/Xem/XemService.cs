using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.DataAugmentation.Xem
{
    public class XemService : ISceneMappingProvider, IHandle<SeriesUpdatedEvent>, IHandle<SeriesRefreshStartingEvent>
    {
        private readonly IChapterService _chapterService;
        private readonly IXemProxy _xemProxy;
        private readonly ISeriesService _seriesService;
        private readonly Logger _logger;
        private readonly ICachedDictionary<bool> _cache;

        public XemService(IChapterService chapterService,
                           IXemProxy xemProxy,
                           ISeriesService seriesService,
                           ICacheManager cacheManager,
                           Logger logger)
        {
            _chapterService = chapterService;
            _xemProxy = xemProxy;
            _seriesService = seriesService;
            _logger = logger;
            _cache = cacheManager.GetCacheDictionary<bool>(GetType(), "mappedTvdbid");
        }

        private void PerformUpdate(Series series)
        {
            _logger.Debug("Updating scene numbering mapping for: {0}", series);

            try
            {
                var mappings = _xemProxy.GetSceneTvdbMappings(series.TvdbId);

                if (!mappings.Any() && !series.UseSceneNumbering)
                {
                    _logger.Debug("Mappings for: {0} are empty, skipping", series);
                    return;
                }

                var chapters = _chapterService.GetChapterBySeries(series.Id);

                foreach (var chapter in chapters)
                {
                    chapter.SceneAbsoluteChapterNumber = null;
                    chapter.SceneVolumeNumber = null;
                    chapter.SceneChapterNumber = null;
                    chapter.UnverifiedSceneNumbering = false;
                }

                foreach (var mapping in mappings)
                {
                    _logger.Debug("Setting scene numbering mappings for {0} S{1:00}E{2:00}", series, mapping.Tvdb.Volume, mapping.Tvdb.Chapter);

                    var chapter = chapters.SingleOrDefault(e => e.VolumeNumber == mapping.Tvdb.Volume && e.ChapterNumber == mapping.Tvdb.Chapter);

                    if (chapter == null)
                    {
                        _logger.Debug("Information hasn't been added to TheTVDB yet, skipping");
                        continue;
                    }

                    if (mapping.Scene.Absolute == 0 &&
                        mapping.Scene.Volume == 0 &&
                        mapping.Scene.Chapter == 0)
                    {
                        _logger.Debug("Mapping for {0} S{1:00}E{2:00} is invalid, skipping", series, mapping.Tvdb.Volume, mapping.Tvdb.Chapter);
                        continue;
                    }

                    chapter.SceneAbsoluteChapterNumber = mapping.Scene.Absolute;
                    chapter.SceneVolumeNumber = mapping.Scene.Volume;
                    chapter.SceneChapterNumber = mapping.Scene.Chapter;
                }

                if (chapters.Any(v => v.SceneChapterNumber.HasValue && v.SceneVolumeNumber != 0))
                {
                    ExtrapolateMappings(series, chapters, mappings);
                }

                _chapterService.UpdateChapters(chapters);
                series.UseSceneNumbering = mappings.Any();
                _seriesService.UpdateSeries(series);

                _logger.Debug("XEM mapping updated for {0}", series);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error updating scene numbering mappings for {0}", series);
            }
        }

        private void ExtrapolateMappings(Series series, List<Chapter> chapters, List<Model.XemSceneTvdbMapping> mappings)
        {
            var mappedChapters = chapters.Where(v => v.VolumeNumber != 0 && v.SceneChapterNumber.HasValue).ToList();
            var mappedVolumes = new HashSet<int>(mappedChapters.Select(v => v.VolumeNumber).Distinct());

            var sceneChapterMappings = mappings.ToLookup(v => v.Scene.Volume)
                                               .ToDictionary(v => v.Key, e => new HashSet<int>(e.Select(v => v.Scene.Chapter)));

            var firstTvdbChapterByVolume = mappings.ToLookup(v => v.Tvdb.Volume)
                                                   .ToDictionary(v => v.Key, e => e.Min(v => v.Tvdb.Chapter));

            var lastSceneVolume = mappings.Select(v => v.Scene.Volume).Max();
            var lastTvdbVolume = mappings.Select(v => v.Tvdb.Volume).Max();

            // Mark all chapters not on the xem as unverified.
            foreach (var chapter in chapters)
            {
                if (chapter.VolumeNumber == 0)
                {
                    continue;
                }

                if (chapter.SceneChapterNumber.HasValue)
                {
                    continue;
                }

                if (mappedVolumes.Contains(chapter.VolumeNumber))
                {
                    // Mark if a mapping exists for an earlier chapter in this volume.
                    if (firstTvdbChapterByVolume[chapter.VolumeNumber] <= chapter.ChapterNumber)
                    {
                        chapter.UnverifiedSceneNumbering = true;
                        continue;
                    }

                    // Mark if a mapping exists with a scene number to this chapter.
                    if (sceneChapterMappings.ContainsKey(chapter.VolumeNumber) &&
                        sceneChapterMappings[chapter.VolumeNumber].Contains(chapter.ChapterNumber))
                    {
                        chapter.UnverifiedSceneNumbering = true;
                        continue;
                    }
                }
                else if (lastSceneVolume != lastTvdbVolume && chapter.VolumeNumber > lastTvdbVolume)
                {
                    chapter.UnverifiedSceneNumbering = true;
                }
            }

            foreach (var chapter in chapters)
            {
                if (chapter.VolumeNumber == 0)
                {
                    continue;
                }

                if (chapter.SceneChapterNumber.HasValue)
                {
                    continue;
                }

                if (chapter.VolumeNumber < lastTvdbVolume)
                {
                    continue;
                }

                if (!chapter.UnverifiedSceneNumbering)
                {
                    continue;
                }

                var volumeMappings = mappings.Where(v => v.Tvdb.Volume == chapter.VolumeNumber).ToList();
                if (volumeMappings.Any(v => v.Tvdb.Chapter >= chapter.ChapterNumber))
                {
                    continue;
                }

                if (volumeMappings.Any())
                {
                    var lastChapterMapping = volumeMappings.OrderBy(v => v.Tvdb.Chapter).Last();
                    var lastSceneVolumeMapping = mappings.Where(v => v.Scene.Volume == lastChapterMapping.Scene.Volume).OrderBy(v => v.Scene.Chapter).Last();

                    if (lastSceneVolumeMapping.Tvdb.Volume == 0)
                    {
                        continue;
                    }

                    var offset = chapter.ChapterNumber - lastChapterMapping.Tvdb.Chapter;

                    chapter.SceneVolumeNumber = lastChapterMapping.Scene.Volume;
                    chapter.SceneChapterNumber = lastChapterMapping.Scene.Chapter + offset;
                    chapter.SceneAbsoluteChapterNumber = lastChapterMapping.Scene.Absolute + offset;
                }
                else if (lastTvdbVolume != lastSceneVolume)
                {
                    var offset = chapter.VolumeNumber - lastTvdbVolume;

                    chapter.SceneVolumeNumber = lastSceneVolume + offset;
                    chapter.SceneChapterNumber = chapter.ChapterNumber;

                    // TODO: SceneAbsoluteChapterNumber.
                }
            }
        }

        private void UpdateXemSeriesIds()
        {
            try
            {
                var ids = _xemProxy.GetXemSeriesIds();

                if (ids.Any())
                {
                    _cache.Update(ids.ToDictionary(v => v.ToString(), v => true));
                    return;
                }

                _cache.ExtendTTL();
                _logger.Warn("Failed to update Xem series list.");
            }
            catch (Exception ex)
            {
                _cache.ExtendTTL();
                _logger.Warn(ex, "Failed to update Xem series list.");
            }
        }

        public List<SceneMapping> GetSceneMappings()
        {
            var mappings = _xemProxy.GetSceneTvdbNames();

            return mappings;
        }

        public void Handle(SeriesUpdatedEvent message)
        {
            if (_cache.IsExpired(TimeSpan.FromHours(3)))
            {
                UpdateXemSeriesIds();
            }

            if (_cache.Count == 0)
            {
                _logger.Debug("Scene numbering is not available");
                return;
            }

            if (!_cache.Find(message.Series.TvdbId.ToString()) && !message.Series.UseSceneNumbering)
            {
                _logger.Debug("Scene numbering is not available for {0} [{1}]", message.Series.Title, message.Series.TvdbId);
                return;
            }

            PerformUpdate(message.Series);
        }

        public void Handle(SeriesRefreshStartingEvent message)
        {
            if (message.ManualTrigger && _cache.IsExpired(TimeSpan.FromMinutes(1)))
            {
                UpdateXemSeriesIds();
            }
        }
    }
}
