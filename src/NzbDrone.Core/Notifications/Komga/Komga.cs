using System.Collections.Generic;
using System.Linq;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Localization;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Notifications.Komga
{
    public class Komga : LibraryScanNotificationBase<KomgaSettings>
    {
        private readonly IKomgaService _komgaService;
        private readonly ISeriesService _seriesService;
        private readonly ILocalizationService _localizationService;

        public Komga(IKomgaService komgaService, ISeriesService seriesService, ILocalizationService localizationService, ICacheManager cacheManager, Logger logger)
            : base(cacheManager, logger)
        {
            _komgaService = komgaService;
            _seriesService = seriesService;
            _localizationService = localizationService;
        }

        public override string Link => "https://komga.org/";
        public override string Name => "Komga";

        protected override void Scan(Series series) => _komgaService.Scan(Settings, series);

        protected override void ScanAllLibraries() => _komgaService.ScanAllLibraries(Settings);

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();
            failures.AddIfNotNull(_komgaService.Test(Settings));

            var volumeFolderSeries = GetVolumeFolderSeries(_seriesService.GetAllSeries(), Definition);

            if (volumeFolderSeries.Any())
            {
                failures.Add(new NzbDroneValidationFailure(string.Empty, _localizationService.GetLocalizedString("NotificationsKomgaValidationVolumeFolders", new Dictionary<string, object> { { "count", volumeFolderSeries.Count } }))
                {
                    IsWarning = true
                });
            }

            return new NzbDroneValidationResult(failures);
        }

        public static List<Series> GetVolumeFolderSeries(IEnumerable<Series> series, ProviderDefinition definition)
        {
            return series.Where(s => s.VolumeFolder && (definition.Tags.Empty() || definition.Tags.Intersect(s.Tags).Any())).ToList();
        }
    }
}
