using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Localization;

namespace NzbDrone.Core.Notifications.Stump
{
    public interface IStumpService
    {
        void Scan(StumpSettings settings, Series series);
        void ScanAllLibraries(StumpSettings settings);
        List<Series> GetSeriesInSeriesBasedLibraries(StumpSettings settings, List<Series> series);
        ValidationFailure Test(StumpSettings settings);
    }

    public class StumpService : IStumpService
    {
        private const string SeriesBasedPattern = "SERIES_BASED";

        private readonly IStumpProxy _proxy;
        private readonly ILocalizationService _localizationService;
        private readonly Logger _logger;

        public StumpService(IStumpProxy proxy, ILocalizationService localizationService, Logger logger)
        {
            _proxy = proxy;
            _localizationService = localizationService;
            _logger = logger;
        }

        public void Scan(StumpSettings settings, Series series)
        {
            var path = MapPath(settings, series);
            var seriesId = series.VolumeFolder || series.EditionFolder ? null : _proxy.FindSeriesId(settings, path);

            if (seriesId != null)
            {
                _logger.Debug("Found series {0} in Stump, scanning", series.Title);
                _proxy.ScanSeries(settings, seriesId);
                return;
            }

            var library = FindLibrary(_proxy.GetLibraries(settings), path);

            if (library != null)
            {
                _logger.Debug("Scanning Stump library {0} for series {1}", library.Name, series.Title);
                _proxy.ScanLibrary(settings, library.Id);
                return;
            }

            _logger.Debug("No Stump library holds {0}, scanning all libraries", path);
            _proxy.ScanAllLibraries(settings);
        }

        public void ScanAllLibraries(StumpSettings settings)
        {
            _proxy.ScanAllLibraries(settings);
        }

        public List<Series> GetSeriesInSeriesBasedLibraries(StumpSettings settings, List<Series> series)
        {
            List<StumpLibraryResource> libraries;

            try
            {
                libraries = _proxy.GetLibraries(settings);
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Unable to read Stump libraries");
                return [];
            }

            return series.Where(s => FindLibrary(libraries, MapPath(settings, s))?.Config?.LibraryPattern == SeriesBasedPattern).ToList();
        }

        public ValidationFailure Test(StumpSettings settings)
        {
            try
            {
                _logger.Debug("Testing connection to Stump: {0}", settings.Address);
                _proxy.GetLibraries(settings);
            }
            catch (HttpException ex) when (ex.Response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return new ValidationFailure("ApiKey", _localizationService.GetLocalizedString("NotificationsValidationInvalidApiKey"));
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Unable to connect to Stump");
                return new ValidationFailure("Host", _localizationService.GetLocalizedString("NotificationsValidationUnableToSendTestMessage", new Dictionary<string, object> { { "exceptionMessage", ex.Message } }));
            }

            return null;
        }

        private static string MapPath(StumpSettings settings, Series series)
        {
            return MediaServerPathMapper.Map(series.Path, settings.MapFrom, settings.MapTo);
        }

        private static StumpLibraryResource FindLibrary(List<StumpLibraryResource> libraries, string path)
        {
            var seriesPath = new OsPath(path);

            return libraries.Where(l => l.Path.IsNotNullOrWhiteSpace() && new OsPath(l.Path).Contains(seriesPath)).MaxBy(l => l.Path.Length);
        }
    }
}
