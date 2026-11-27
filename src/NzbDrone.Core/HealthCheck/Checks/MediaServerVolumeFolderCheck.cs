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
    public class MediaServerVolumeFolderCheck : HealthCheckBase
    {
        private readonly INotificationFactory _notificationFactory;
        private readonly ISeriesService _seriesService;

        public MediaServerVolumeFolderCheck(INotificationFactory notificationFactory, ISeriesService seriesService, ILocalizationService localizationService)
            : base(localizationService)
        {
            _notificationFactory = notificationFactory;
            _seriesService = seriesService;
        }

        public override HealthCheck Check()
        {
            var mediaServers = _notificationFactory.GetAvailableProviders().OfType<IVolumeFolderSeriesNotification>().ToList();

            if (mediaServers.Empty())
            {
                return new HealthCheck(GetType());
            }

            var series = _seriesService.GetAllSeries().Where(s => s.VolumeFolder).ToList();

            if (series.Empty())
            {
                return new HealthCheck(GetType());
            }

            var splitSeries = mediaServers.Select(n => new MediaServerSeries(n.Name, n.GetVolumeFolderSeries(series))).Where(n => n.Series.Any()).ToList();

            if (splitSeries.Empty())
            {
                return new HealthCheck(GetType());
            }

            return new HealthCheck(GetType(),
                HealthCheckResult.Warning,
                HealthCheckReason.MediaServerVolumeFolder,
                _localizationService.GetLocalizedString("MediaServerVolumeFolderHealthCheckMessage", new Dictionary<string, object>
                {
                    { "serviceName", splitSeries.Select(n => n.Name).Distinct().Join(", ") },
                    { "series", splitSeries.SelectMany(n => n.Series).DistinctBy(s => s.Id).Select(s => s.Title).Join(", ") }
                }),
                "#media-server-volume-folders");
        }

        private sealed record MediaServerSeries(string Name, List<Series> Series);
    }
}
