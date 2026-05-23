using System;
using System.Linq;
using NLog;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Comic
{
    public interface ICheckIfSeriesShouldBeRefreshed
    {
        bool ShouldRefresh(Series series);
    }

    public class ShouldRefreshSeries : ICheckIfSeriesShouldBeRefreshed
    {
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public ShouldRefreshSeries(IWorkService workService, Logger logger)
        {
            _workService = workService;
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

                var works = _workService.GetWorksBySeries(series.Id);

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

                var lastWork = works.MaxBy(e => e.ReleaseDateUtc);

                if (lastWork != null && lastWork.ReleaseDateUtc > DateTime.UtcNow.AddDays(-30))
                {
                    _logger.Trace("Last work in {0} released less than 30 days ago, should refresh.", series.Title);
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
