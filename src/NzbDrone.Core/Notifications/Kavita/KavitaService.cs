using System;
using System.Collections.Generic;
using System.Net;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Localization;

namespace NzbDrone.Core.Notifications.Kavita
{
    public interface IKavitaService
    {
        void Scan(KavitaSettings settings, Series series);
        void ScanAllLibraries(KavitaSettings settings);
        ValidationFailure Test(KavitaSettings settings);
    }

    public class KavitaService : IKavitaService
    {
        private readonly IKavitaProxy _proxy;
        private readonly ILocalizationService _localizationService;
        private readonly Logger _logger;

        public KavitaService(IKavitaProxy proxy, ILocalizationService localizationService, Logger logger)
        {
            _proxy = proxy;
            _localizationService = localizationService;
            _logger = logger;
        }

        public void Scan(KavitaSettings settings, Series series)
        {
            _proxy.ScanFolder(settings, MediaServerPathMapper.Map(series.Path, settings.MapFrom, settings.MapTo));
        }

        public void ScanAllLibraries(KavitaSettings settings)
        {
            _proxy.ScanAllLibraries(settings, _proxy.Authenticate(settings).Token);
        }

        public ValidationFailure Test(KavitaSettings settings)
        {
            try
            {
                _logger.Debug("Testing connection to Kavita: {0}", settings.Address);
                var user = _proxy.Authenticate(settings);
                _proxy.GetLibraries(settings, user.Token);
            }
            catch (HttpException ex) when (ex.Response.StatusCode == HttpStatusCode.Forbidden)
            {
                return new ValidationFailure("ApiKey", _localizationService.GetLocalizedString("NotificationsKavitaValidationAdminRequired"));
            }
            catch (HttpException ex) when (ex.Response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return new ValidationFailure("ApiKey", _localizationService.GetLocalizedString("NotificationsValidationInvalidApiKey"));
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Unable to connect to Kavita");
                return new ValidationFailure("Host", _localizationService.GetLocalizedString("NotificationsValidationUnableToSendTestMessage", new Dictionary<string, object> { { "exceptionMessage", ex.Message } }));
            }

            return null;
        }
    }
}
