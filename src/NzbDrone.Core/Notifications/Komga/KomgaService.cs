using System;
using System.Collections.Generic;
using System.Net;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Localization;

namespace NzbDrone.Core.Notifications.Komga
{
    public interface IKomgaService
    {
        void Scan(KomgaSettings settings, Series series);
        void ScanAllLibraries(KomgaSettings settings);
        ValidationFailure Test(KomgaSettings settings);
    }

    public class KomgaService : IKomgaService
    {
        private readonly IKomgaProxy _proxy;
        private readonly ILocalizationService _localizationService;
        private readonly Logger _logger;

        public KomgaService(IKomgaProxy proxy, ILocalizationService localizationService, Logger logger)
        {
            _proxy = proxy;
            _localizationService = localizationService;
            _logger = logger;
        }

        public void Scan(KomgaSettings settings, Series series)
        {
            if (settings.LibraryId.IsNotNullOrWhiteSpace())
            {
                _logger.Debug("Scanning Komga library {0} for series {1}", settings.LibraryId, series.Title);
                _proxy.ScanLibrary(settings, settings.LibraryId);
                return;
            }

            var komgaSeries = _proxy.FindSeries(settings, series);

            if (komgaSeries != null)
            {
                _logger.Debug("Found series {0} in Komga library {1}, scanning", series.Title, komgaSeries.LibraryId);
                _proxy.ScanLibrary(settings, komgaSeries.LibraryId);
            }
            else
            {
                _logger.Debug("Series {0} not found in Komga, scanning all libraries", series.Title);
                ScanAllLibraries(settings);
            }
        }

        public void ScanAllLibraries(KomgaSettings settings)
        {
            _logger.Debug("Scanning all Komga libraries");
            var libraries = _proxy.GetLibraries(settings);

            foreach (var library in libraries)
            {
                _proxy.ScanLibrary(settings, library.Id);
            }
        }

        public ValidationFailure Test(KomgaSettings settings)
        {
            try
            {
                _logger.Debug("Testing connection to Komga: {0}", settings.Address);
                _proxy.GetLibraries(settings);
            }
            catch (HttpException ex)
            {
                if (ex.Response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    return new ValidationFailure("ApiKey", _localizationService.GetLocalizedString("NotificationsValidationInvalidApiKey"));
                }

                _logger.Trace(ex, "Error when connecting to Komga");
                return new ValidationFailure("Host", _localizationService.GetLocalizedString("NotificationsValidationUnableToSendTestMessage", new Dictionary<string, object> { { "exceptionMessage", ex.Message } }));
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Unable to connect to Komga");
                return new ValidationFailure("Host", _localizationService.GetLocalizedString("NotificationsValidationUnableToSendTestMessage", new Dictionary<string, object> { { "exceptionMessage", ex.Message } }));
            }

            return null;
        }
    }
}
