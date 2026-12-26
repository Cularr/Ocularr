using FluentValidation.Results;
using NLog;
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
            return settings.TestConnection("Kavita", () => _proxy.GetLibraries(settings, _proxy.Authenticate(settings).Token), _localizationService, _logger, "NotificationsKavitaValidationAdminRequired");
        }
    }
}
