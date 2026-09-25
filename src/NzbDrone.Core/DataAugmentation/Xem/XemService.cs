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
        private readonly IEpisodeService _episodeService;
        private readonly IXemProxy _xemProxy;
        private readonly ISeriesService _seriesService;
        private readonly Logger _logger;
        private readonly ICachedDictionary<bool> _cache;

        public XemService(IEpisodeService episodeService,
                           IXemProxy xemProxy,
                           ISeriesService seriesService,
                           ICacheManager cacheManager,
                           Logger logger)
        {
            _episodeService = episodeService;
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

                var episodes = _episodeService.GetEpisodeBySeries(series.Id);

                foreach (var episode in episodes)
                {
                    episode.SceneAbsoluteEpisodeNumber = null;
                    episode.SceneVolumeNumber = null;
                    episode.SceneEpisodeNumber = null;
                    episode.UnverifiedSceneNumbering = false;
                }

                foreach (var mapping in mappings)
                {
                    _logger.Debug("Setting scene numbering mappings for {0} S{1:00}E{2:00}", series, mapping.Tvdb.Volume, mapping.Tvdb.Episode);

                    var episode = episodes.SingleOrDefault(e => e.VolumeNumber == mapping.Tvdb.Volume && e.EpisodeNumber == mapping.Tvdb.Episode);

                    if (episode == null)
                    {
                        _logger.Debug("Information hasn't been added to TheTVDB yet, skipping");
                        continue;
                    }

                    if (mapping.Scene.Absolute == 0 &&
                        mapping.Scene.Volume == 0 &&
                        mapping.Scene.Episode == 0)
                    {
                        _logger.Debug("Mapping for {0} S{1:00}E{2:00} is invalid, skipping", series, mapping.Tvdb.Volume, mapping.Tvdb.Episode);
                        continue;
                    }

                    episode.SceneAbsoluteEpisodeNumber = mapping.Scene.Absolute;
                    episode.SceneVolumeNumber = mapping.Scene.Volume;
                    episode.SceneEpisodeNumber = mapping.Scene.Episode;
                }

                if (episodes.Any(v => v.SceneEpisodeNumber.HasValue && v.SceneVolumeNumber != 0))
                {
                    ExtrapolateMappings(series, episodes, mappings);
                }

                _episodeService.UpdateEpisodes(episodes);
                series.UseSceneNumbering = mappings.Any();
                _seriesService.UpdateSeries(series);

                _logger.Debug("XEM mapping updated for {0}", series);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error updating scene numbering mappings for {0}", series);
            }
        }

        private void ExtrapolateMappings(Series series, List<Episode> episodes, List<Model.XemSceneTvdbMapping> mappings)
        {
            var mappedEpisodes = episodes.Where(v => v.VolumeNumber != 0 && v.SceneEpisodeNumber.HasValue).ToList();
            var mappedVolumes = new HashSet<int>(mappedEpisodes.Select(v => v.VolumeNumber).Distinct());

            var sceneEpisodeMappings = mappings.ToLookup(v => v.Scene.Volume)
                                               .ToDictionary(v => v.Key, e => new HashSet<int>(e.Select(v => v.Scene.Episode)));

            var firstTvdbEpisodeByVolume = mappings.ToLookup(v => v.Tvdb.Volume)
                                                   .ToDictionary(v => v.Key, e => e.Min(v => v.Tvdb.Episode));

            var lastSceneVolume = mappings.Select(v => v.Scene.Volume).Max();
            var lastTvdbVolume = mappings.Select(v => v.Tvdb.Volume).Max();

            // Mark all episodes not on the xem as unverified.
            foreach (var episode in episodes)
            {
                if (episode.VolumeNumber == 0)
                {
                    continue;
                }

                if (episode.SceneEpisodeNumber.HasValue)
                {
                    continue;
                }

                if (mappedVolumes.Contains(episode.VolumeNumber))
                {
                    // Mark if a mapping exists for an earlier episode in this volume.
                    if (firstTvdbEpisodeByVolume[episode.VolumeNumber] <= episode.EpisodeNumber)
                    {
                        episode.UnverifiedSceneNumbering = true;
                        continue;
                    }

                    // Mark if a mapping exists with a scene number to this episode.
                    if (sceneEpisodeMappings.ContainsKey(episode.VolumeNumber) &&
                        sceneEpisodeMappings[episode.VolumeNumber].Contains(episode.EpisodeNumber))
                    {
                        episode.UnverifiedSceneNumbering = true;
                        continue;
                    }
                }
                else if (lastSceneVolume != lastTvdbVolume && episode.VolumeNumber > lastTvdbVolume)
                {
                    episode.UnverifiedSceneNumbering = true;
                }
            }

            foreach (var episode in episodes)
            {
                if (episode.VolumeNumber == 0)
                {
                    continue;
                }

                if (episode.SceneEpisodeNumber.HasValue)
                {
                    continue;
                }

                if (episode.VolumeNumber < lastTvdbVolume)
                {
                    continue;
                }

                if (!episode.UnverifiedSceneNumbering)
                {
                    continue;
                }

                var volumeMappings = mappings.Where(v => v.Tvdb.Volume == episode.VolumeNumber).ToList();
                if (volumeMappings.Any(v => v.Tvdb.Episode >= episode.EpisodeNumber))
                {
                    continue;
                }

                if (volumeMappings.Any())
                {
                    var lastEpisodeMapping = volumeMappings.OrderBy(v => v.Tvdb.Episode).Last();
                    var lastSceneVolumeMapping = mappings.Where(v => v.Scene.Volume == lastEpisodeMapping.Scene.Volume).OrderBy(v => v.Scene.Episode).Last();

                    if (lastSceneVolumeMapping.Tvdb.Volume == 0)
                    {
                        continue;
                    }

                    var offset = episode.EpisodeNumber - lastEpisodeMapping.Tvdb.Episode;

                    episode.SceneVolumeNumber = lastEpisodeMapping.Scene.Volume;
                    episode.SceneEpisodeNumber = lastEpisodeMapping.Scene.Episode + offset;
                    episode.SceneAbsoluteEpisodeNumber = lastEpisodeMapping.Scene.Absolute + offset;
                }
                else if (lastTvdbVolume != lastSceneVolume)
                {
                    var offset = episode.VolumeNumber - lastTvdbVolume;

                    episode.SceneVolumeNumber = lastSceneVolume + offset;
                    episode.SceneEpisodeNumber = episode.EpisodeNumber;

                    // TODO: SceneAbsoluteEpisodeNumber.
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
