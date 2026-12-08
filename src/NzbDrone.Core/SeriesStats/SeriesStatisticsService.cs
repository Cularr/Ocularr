using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.SeriesStats
{
    public interface ISeriesStatisticsService
    {
        List<SeriesStatistics> SeriesStatistics();
        SeriesStatistics SeriesStatistics(int seriesId, int qualityProfileId);
    }

    public class SeriesStatisticsService : ISeriesStatisticsService
    {
        private readonly ISeriesStatisticsRepository _seriesStatisticsRepository;
        private readonly ISeriesService _seriesService;
        private readonly IQualityProfileService _qualityProfileService;

        public SeriesStatisticsService(ISeriesStatisticsRepository seriesStatisticsRepository,
                                       ISeriesService seriesService,
                                       IQualityProfileService qualityProfileService)
        {
            _seriesStatisticsRepository = seriesStatisticsRepository;
            _seriesService = seriesService;
            _qualityProfileService = qualityProfileService;
        }

        public List<SeriesStatistics> SeriesStatistics()
        {
            var volumeStatistics = _seriesStatisticsRepository.SeriesStatistics();
            var volumeWorkStatistics = _seriesStatisticsRepository.VolumeStatistics().ToLookup(s => s.SeriesId);
            var seriesProfiles = _seriesService.GetAllSeriesQualityProfiles();
            var hiddenEditions = _seriesStatisticsRepository.HiddenEditionsMonitored();
            var profiles = _qualityProfileService.All().ToDictionary(p => p.Id);

            return volumeStatistics
                .GroupBy(s => s.SeriesId)
                .Select(s =>
                {
                    var profileId = seriesProfiles.GetValueOrDefault(s.Key);
                    profiles.TryGetValue(profileId, out var profile);
                    var statistics = MapSeriesStatistics(s.ToList(), volumeWorkStatistics[s.Key].ToList(), profile);
                    statistics.HiddenEditionsMonitored = hiddenEditions.GetValueOrDefault(s.Key);

                    return statistics;
                })
                .ToList();
        }

        public SeriesStatistics SeriesStatistics(int seriesId, int qualityProfileId)
        {
            var stats = _seriesStatisticsRepository.SeriesStatistics(seriesId);

            if (stats == null || stats.Count == 0)
            {
                return new SeriesStatistics();
            }

            var profile = _qualityProfileService.Get(qualityProfileId);

            var statistics = MapSeriesStatistics(stats, _seriesStatisticsRepository.VolumeStatistics(seriesId), profile);
            statistics.HiddenEditionsMonitored = _seriesStatisticsRepository.HiddenEditionsMonitored(seriesId).GetValueOrDefault(seriesId);

            return statistics;
        }

        private SeriesStatistics MapSeriesStatistics(List<VolumeStatistics> volumeStatistics, List<VolumeStatistics> volumeWorkStatistics, QualityProfile profile)
        {
            var seriesStatistics = new SeriesStatistics
            {
                VolumeStatistics = volumeWorkStatistics,
                SeriesId = volumeStatistics.First().SeriesId,
                WorkFileCount = volumeStatistics.Sum(s => s.WorkFileCount),
                FileCount = volumeStatistics.Sum(s => s.FileCount),
                ChapterCount = volumeStatistics.Sum(s => s.ChapterCount),
                EditionChapterCount = volumeStatistics.Sum(s => s.EditionChapterCount),
                EditionWorkFileCount = volumeStatistics.Sum(s => s.EditionWorkFileCount),
                TotalChapterCount = volumeStatistics.Sum(s => s.TotalChapterCount),
                MonitoredChapterCount = volumeStatistics.Sum(s => s.MonitoredChapterCount),
                SizeOnDisk = volumeStatistics.Sum(s => s.SizeOnDisk),
                ReleaseGroups = volumeStatistics.SelectMany(s => s.ReleaseGroups).Distinct().ToList(),
                ReleaseTypes = volumeStatistics.SelectMany(s => s.ReleaseTypes).Distinct().OrderBy(s => s).ToList(),
                WorkFileQualities = SortQualities(volumeStatistics.SelectMany(s => s.WorkFileQualities).Distinct().ToList(), profile)
            };

            var nextReleasing = volumeStatistics.Where(s => s.NextReleasing != null).MinBy(s => s.NextReleasing);
            var previousReleasing = volumeStatistics.Where(s => s.PreviousReleasing != null).MaxBy(s => s.PreviousReleasing);
            var lastReleased = volumeStatistics.Where(s => s.VolumeNumber > 0 && s.LastReleased != null).MaxBy(s => s.LastReleased);

            seriesStatistics.NextReleasing = nextReleasing?.NextReleasing;
            seriesStatistics.PreviousReleasing = previousReleasing?.PreviousReleasing;
            seriesStatistics.LastReleased = lastReleased?.LastReleased;

            return seriesStatistics;
        }

        private static List<Quality> SortQualities(List<Quality> qualities, QualityProfile profile)
        {
            if (profile == null)
            {
                return qualities;
            }

            return qualities.OrderBy(q => profile.GetIndex(q.Id).Index).ToList();
        }
    }
}
