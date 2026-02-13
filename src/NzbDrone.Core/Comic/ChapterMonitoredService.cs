using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Comic
{
    public interface IChapterMonitoredService
    {
        void SetChapterMonitoredStatus(Series series, MonitoringOptions monitoringOptions);
    }

    public class ChapterMonitoredService : IChapterMonitoredService
    {
        private readonly ISeriesService _seriesService;
        private readonly IChapterService _chapterService;
        private readonly Logger _logger;

        public ChapterMonitoredService(ISeriesService seriesService, IChapterService chapterService, Logger logger)
        {
            _seriesService = seriesService;
            _chapterService = chapterService;
            _logger = logger;
        }

        public void SetChapterMonitoredStatus(Series series, MonitoringOptions monitoringOptions)
        {
            // Update the series without changing the chapters
            if (monitoringOptions == null)
            {
                _seriesService.UpdateSeries(series, false);
                return;
            }

            // Fallback for v2 endpoints
            if (monitoringOptions.Monitor == MonitorTypes.Unknown)
            {
                LegacySetChapterMonitoredStatus(series, monitoringOptions);
                return;
            }

            // Skip chapter level monitoring and use volume information when series was added
            if (monitoringOptions.Monitor == MonitorTypes.Skip)
            {
                return;
            }

            var firstVolume = series.Volumes.Select(s => s.VolumeNumber).Where(s => s > 0).MinOrDefault();
            var lastVolume = series.Volumes.Select(s => s.VolumeNumber).MaxOrDefault();

            _logger.Debug("[{0}] Setting chapter monitored status to {1}", series.Title, monitoringOptions.Monitor);

            var monitoredVolumes = _chapterService.SetChapterMonitoredBySeries(series.Id, monitoringOptions.Monitor, firstVolume, lastVolume);

            foreach (var volume in series.Volumes)
            {
                var volumeNumber = volume.VolumeNumber;

                // Monitor the last volume when:
                // - Not specials
                // - The latest volume
                // - Set to monitor all chapters
                // - Set to monitor future chapters and series is continuing or not yet released
                if (volumeNumber > 0 &&
                    volumeNumber == lastVolume &&
                    (monitoringOptions.Monitor == MonitorTypes.All ||
                     (monitoringOptions.Monitor == MonitorTypes.Future && series.Status is SeriesStatusType.Ongoing or SeriesStatusType.Hiatus or SeriesStatusType.Upcoming)))
                {
                    volume.Monitored = true;
                }
                else if (volumeNumber == firstVolume && monitoringOptions.Monitor == MonitorTypes.Pilot)
                {
                    // Don't monitor volume 1 if only the pilot chapter is monitored
                    volume.Monitored = false;
                }
                else if (monitoredVolumes.Contains(volumeNumber))
                {
                    // Monitor the volume if it has any monitor chapters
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

        private void LegacySetChapterMonitoredStatus(Series series, MonitoringOptions monitoringOptions)
        {
            _logger.Debug("[{0}] Setting chapter monitored status.", series.Title);

            var chapters = _chapterService.GetChapterBySeries(series.Id);

            if (monitoringOptions.IgnoreChaptersWithFiles)
            {
                _logger.Debug("Unmonitoring Chapters with Files");
                ToggleChaptersMonitoredState(chapters.Where(e => e.HasFile), false);
            }
            else
            {
                _logger.Debug("Monitoring Chapters with Files");
                ToggleChaptersMonitoredState(chapters.Where(e => e.HasFile), true);
            }

            if (monitoringOptions.IgnoreChaptersWithoutFiles)
            {
                _logger.Debug("Unmonitoring Chapters without Files");
                ToggleChaptersMonitoredState(chapters.Where(e => !e.HasFile && e.ReleaseDateUtc.HasValue && e.ReleaseDateUtc.Value.Before(DateTime.UtcNow)), false);
            }
            else
            {
                _logger.Debug("Monitoring Chapters without Files");
                ToggleChaptersMonitoredState(chapters.Where(e => !e.HasFile && e.ReleaseDateUtc.HasValue && e.ReleaseDateUtc.Value.Before(DateTime.UtcNow)), true);
            }

            var lastVolume = series.Volumes.Select(s => s.VolumeNumber).MaxOrDefault();

            foreach (var s in series.Volumes)
            {
                var volume = s;

                // If the volume is unmonitored we should unmonitor all chapters in that volume

                if (!volume.Monitored)
                {
                    _logger.Debug("Unmonitoring all chapters in volume {0}", volume.VolumeNumber);
                    ToggleChaptersMonitoredState(chapters.Where(e => e.VolumeNumber == volume.VolumeNumber), false);
                }

                // If the volume is not the latest volume and all it's chapters are unmonitored the volume will be unmonitored

                if (volume.VolumeNumber < lastVolume)
                {
                    if (chapters.Where(e => e.VolumeNumber == volume.VolumeNumber).All(e => !e.Monitored))
                    {
                        _logger.Debug("Unmonitoring volume {0} because all chapters are not monitored", volume.VolumeNumber);
                        volume.Monitored = false;
                    }
                }
            }

            _chapterService.UpdateChapters(chapters);

            _seriesService.UpdateSeries(series, false);
        }

        private void ToggleChaptersMonitoredState(IEnumerable<Chapter> chapters, bool monitored)
        {
            foreach (var chapter in chapters)
            {
                chapter.Monitored = monitored;
            }
        }

        private void ToggleChaptersMonitoredState(List<Chapter> chapters, Func<Chapter, bool> predicate)
        {
            ToggleChaptersMonitoredState(chapters.Where(predicate), true);
            ToggleChaptersMonitoredState(chapters.Where(e => !predicate(e)), false);
        }
    }
}
