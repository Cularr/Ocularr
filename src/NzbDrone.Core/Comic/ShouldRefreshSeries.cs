using System;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Comic
{
    public interface ICheckIfSeriesShouldBeRefreshed
    {
        bool ShouldRefresh(Series series);
    }

    public class ShouldRefreshSeries : ICheckIfSeriesShouldBeRefreshed
    {
        private readonly IChapterService _chapterService;
        private readonly Logger _logger;

        public ShouldRefreshSeries(IChapterService chapterService, Logger logger)
        {
            _chapterService = chapterService;
            _logger = logger;
        }

        public bool ShouldRefresh(Series series)
        {
            try
            {
                if (series.LastInfoSync < DateTime.UtcNow.AddDays(-30))
                {
                    _logger.Trace("Series {0} last updated more than 30 days ago, should refresh.", series.Title);
                    return true;
                }

                var chapters = _chapterService.GetChapterBySeries(series.Id);

                var atLeastOneReleasedChapterWithoutTitle = chapters.Any(e =>
                    e.VolumeNumber > 0 &&
                    e.ReleaseDateUtc.HasValue && e.ReleaseDateUtc.Value.Before(DateTime.UtcNow) &&
                    e.Title.Equals("TBA", StringComparison.Ordinal));

                if (atLeastOneReleasedChapterWithoutTitle)
                {
                    _logger.Trace("Series {0} with at least one released chapter with TBA title, should refresh.",
                        series.Title);
                    return true;
                }

                if (series.LastInfoSync >= DateTime.UtcNow.AddHours(-6))
                {
                    _logger.Trace("Series {0} last updated less than 6 hours ago, should not be refreshed.",
                        series.Title);
                    return false;
                }

                if (series.Status is not (SeriesStatusType.Cancelled or SeriesStatusType.Completed or SeriesStatusType.Hiatus))
                {
                    _logger.Trace("Series {0} is not ended, should refresh.", series.Title);
                    return true;
                }

                var lastChapter = chapters.MaxBy(e => e.ReleaseDateUtc);

                if (lastChapter != null && lastChapter.ReleaseDateUtc > DateTime.UtcNow.AddDays(-30))
                {
                    _logger.Trace("Last chapter in {0} released less than 30 days ago, should refresh.", series.Title);
                    return true;
                }

                _logger.Trace("Series {0} ended long ago, should not be refreshed.", series.Title);
                return false;
            }
            catch (Exception e)
            {
                _logger.Error(e, "Unable to determine if series should refresh, will try to refresh.");
                return true;
            }
        }
    }
}
