using System.Collections.Generic;
using System.Linq;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Notifications.Stump
{
    public class Stump : LibraryScanNotificationBase<StumpSettings>, IVolumeFolderSeriesNotification
    {
        private readonly IStumpService _stumpService;
        private readonly ISeriesService _seriesService;
        private readonly ILocalizationService _localizationService;

        public Stump(IStumpService stumpService, ISeriesService seriesService, ILocalizationService localizationService, ICacheManager cacheManager, Logger logger)
            : base(cacheManager, logger)
        {
            _stumpService = stumpService;
            _seriesService = seriesService;
            _localizationService = localizationService;
        }

        public override string Link => "https://www.stumpapp.dev/";
        public override string Name => "Stump";

        protected override void Scan(Series series)
        {
            _stumpService.Scan(Settings, series);
        }

        protected override void ScanAllLibraries()
        {
            _stumpService.ScanAllLibraries(Settings);
        }

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();
            failures.AddIfNotNull(_stumpService.Test(Settings));

            if (failures.Empty())
            {
                var volumeFolderSeries = GetVolumeFolderSeries(_seriesService.GetAllSeries());

                if (volumeFolderSeries.Any())
                {
                    failures.Add(VolumeFolderWarning(_localizationService, volumeFolderSeries.Count));
                }
            }

            return new NzbDroneValidationResult(failures);
        }

        public List<Series> GetVolumeFolderSeries(IEnumerable<Series> series)
        {
            var volumeFolderSeries = FilterVolumeFolderSeries(series);

            return volumeFolderSeries.Empty() ? volumeFolderSeries : _stumpService.GetSeriesInSeriesBasedLibraries(Settings, volumeFolderSeries);
        }
    }
}
