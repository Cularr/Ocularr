using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Comic
{
    public interface IEpisodeMonitoredService
    {
        void SetEpisodeMonitoredStatus(Series series, MonitoringOptions monitoringOptions);
    }

    public class EpisodeMonitoredService : IEpisodeMonitoredService
    {
        private readonly ISeriesService _seriesService;
        private readonly IEpisodeService _episodeService;
        private readonly Logger _logger;

        public EpisodeMonitoredService(ISeriesService seriesService, IEpisodeService episodeService, Logger logger)
        {
            _seriesService = seriesService;
            _episodeService = episodeService;
            _logger = logger;
        }

        public void SetEpisodeMonitoredStatus(Series series, MonitoringOptions monitoringOptions)
        {
            // Update the series without changing the episodes
            if (monitoringOptions == null)
            {
                _seriesService.UpdateSeries(series, false);
                return;
            }

            // Fallback for v2 endpoints
            if (monitoringOptions.Monitor == MonitorTypes.Unknown)
            {
                LegacySetEpisodeMonitoredStatus(series, monitoringOptions);
                return;
            }

            // Skip episode level monitoring and use volume information when series was added
            if (monitoringOptions.Monitor == MonitorTypes.Skip)
            {
                return;
            }

            var firstVolume = series.Volumes.Select(s => s.VolumeNumber).Where(s => s > 0).MinOrDefault();
            var lastVolume = series.Volumes.Select(s => s.VolumeNumber).MaxOrDefault();

            _logger.Debug("[{0}] Setting episode monitored status to {1}", series.Title, monitoringOptions.Monitor);

            var monitoredVolumes = _episodeService.SetEpisodeMonitoredBySeries(series.Id, monitoringOptions.Monitor, firstVolume, lastVolume);

            foreach (var volume in series.Volumes)
            {
                var volumeNumber = volume.VolumeNumber;

                // Monitor the last volume when:
                // - Not specials
                // - The latest volume
                // - Set to monitor all episodes
                // - Set to monitor future episodes and series is continuing or not yet released
                if (volumeNumber > 0 &&
                    volumeNumber == lastVolume &&
                    (monitoringOptions.Monitor == MonitorTypes.All ||
                     (monitoringOptions.Monitor == MonitorTypes.Future && series.Status is SeriesStatusType.Continuing or SeriesStatusType.Upcoming)))
                {
                    volume.Monitored = true;
                }
                else if (volumeNumber == firstVolume && monitoringOptions.Monitor == MonitorTypes.Pilot)
                {
                    // Don't monitor volume 1 if only the pilot episode is monitored
                    volume.Monitored = false;
                }
                else if (monitoredVolumes.Contains(volumeNumber))
                {
                    // Monitor the volume if it has any monitor episodes
                    volume.Monitored = true;
                }

                // Don't monitor the volume
                else
                {
                    volume.Monitored = false;
                }
            }

            _seriesService.UpdateSeries(series, false);
        }

        private void LegacySetEpisodeMonitoredStatus(Series series, MonitoringOptions monitoringOptions)
        {
            _logger.Debug("[{0}] Setting episode monitored status.", series.Title);

            var episodes = _episodeService.GetEpisodeBySeries(series.Id);

            if (monitoringOptions.IgnoreEpisodesWithFiles)
            {
                _logger.Debug("Unmonitoring Episodes with Files");
                ToggleEpisodesMonitoredState(episodes.Where(e => e.HasFile), false);
            }
            else
            {
                _logger.Debug("Monitoring Episodes with Files");
                ToggleEpisodesMonitoredState(episodes.Where(e => e.HasFile), true);
            }

            if (monitoringOptions.IgnoreEpisodesWithoutFiles)
            {
                _logger.Debug("Unmonitoring Episodes without Files");
                ToggleEpisodesMonitoredState(episodes.Where(e => !e.HasFile && e.ReleaseDateUtc.HasValue && e.ReleaseDateUtc.Value.Before(DateTime.UtcNow)), false);
            }
            else
            {
                _logger.Debug("Monitoring Episodes without Files");
                ToggleEpisodesMonitoredState(episodes.Where(e => !e.HasFile && e.ReleaseDateUtc.HasValue && e.ReleaseDateUtc.Value.Before(DateTime.UtcNow)), true);
            }

            var lastVolume = series.Volumes.Select(s => s.VolumeNumber).MaxOrDefault();

            foreach (var s in series.Volumes)
            {
                var volume = s;

                // If the volume is unmonitored we should unmonitor all episodes in that volume

                if (!volume.Monitored)
                {
                    _logger.Debug("Unmonitoring all episodes in volume {0}", volume.VolumeNumber);
                    ToggleEpisodesMonitoredState(episodes.Where(e => e.VolumeNumber == volume.VolumeNumber), false);
                }

                // If the volume is not the latest volume and all it's episodes are unmonitored the volume will be unmonitored

                if (volume.VolumeNumber < lastVolume)
                {
                    if (episodes.Where(e => e.VolumeNumber == volume.VolumeNumber).All(e => !e.Monitored))
                    {
                        _logger.Debug("Unmonitoring volume {0} because all episodes are not monitored", volume.VolumeNumber);
                        volume.Monitored = false;
                    }
                }
            }

            _episodeService.UpdateEpisodes(episodes);

            _seriesService.UpdateSeries(series, false);
        }

        private void ToggleEpisodesMonitoredState(IEnumerable<Episode> episodes, bool monitored)
        {
            foreach (var episode in episodes)
            {
                episode.Monitored = monitored;
            }
        }

        private void ToggleEpisodesMonitoredState(List<Episode> episodes, Func<Episode, bool> predicate)
        {
            ToggleEpisodesMonitoredState(episodes.Where(predicate), true);
            ToggleEpisodesMonitoredState(episodes.Where(e => !predicate(e)), false);
        }
    }
}
