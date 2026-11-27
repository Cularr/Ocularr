using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.ThingiProvider.Events;

namespace NzbDrone.Core.HealthCheck.Checks
{
    [CheckOn(typeof(ProviderAddedEvent<INotification>))]
    [CheckOn(typeof(ProviderUpdatedEvent<INotification>))]
    [CheckOn(typeof(ProviderDeletedEvent<INotification>))]
    [CheckOn(typeof(SeriesAddedEvent))]
    [CheckOn(typeof(SeriesEditedEvent))]
    [CheckOn(typeof(SeriesBulkEditedEvent))]
    [CheckOn(typeof(SeriesDeletedEvent))]
    public class KomgaVolumeFolderCheck : HealthCheckBase
    {
        private readonly INotificationFactory _notificationFactory;
        private readonly ISeriesService _seriesService;

        public KomgaVolumeFolderCheck(INotificationFactory notificationFactory, ISeriesService seriesService, ILocalizationService localizationService)
            : base(localizationService)
        {
            _notificationFactory = notificationFactory;
            _seriesService = seriesService;
        }

        public override HealthCheck Check()
        {
            var komgaConnections = _notificationFactory.All().Where(n => n.Enable && n.Implementation == nameof(Notifications.Komga.Komga)).ToList();

            if (komgaConnections.Empty())
            {
                return new HealthCheck(GetType());
            }

            var series = _seriesService.GetAllSeries();
            var volumeFolderSeries = komgaConnections.SelectMany(n => Notifications.Komga.Komga.GetVolumeFolderSeries(series, n)).DistinctBy(s => s.Id).ToList();

            if (volumeFolderSeries.Empty())
            {
                return new HealthCheck(GetType());
            }

            return new HealthCheck(GetType(),
                HealthCheckResult.Warning,
                HealthCheckReason.KomgaVolumeFolder,
                _localizationService.GetLocalizedString("KomgaVolumeFolderHealthCheckMessage", new Dictionary<string, object>
                {
                    { "series", volumeFolderSeries.Select(s => s.Title).Join(", ") }
                }),
                "#komga-volume-folders");
        }
    }
}
