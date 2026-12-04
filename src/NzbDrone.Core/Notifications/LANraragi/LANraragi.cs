using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Notifications.LANraragi
{
    public class LANraragi : LibraryScanNotificationBase<LANraragiSettings>
    {
        private readonly ILANraragiService _lanraragiService;
        private readonly ISeriesService _seriesService;
        private readonly ILocalizationService _localizationService;
        private readonly ConcurrentQueue<Series> _unfinished = new();

        public LANraragi(ILANraragiService lanraragiService, ISeriesService seriesService, ILocalizationService localizationService, ICacheManager cacheManager, Logger logger)
            : base(cacheManager, logger)
        {
            _lanraragiService = lanraragiService;
            _seriesService = seriesService;
            _localizationService = localizationService;
        }

        public override string Link => "https://github.com/Difegue/LANraragi";
        public override string Name => "LANraragi";

        protected override void Scan(Series series)
        {
            if (_lanraragiService.Sync(Settings, series))
            {
                _unfinished.Enqueue(series);
            }
        }

        public override void ProcessQueue()
        {
            base.ProcessQueue();

            while (_unfinished.TryDequeue(out var series))
            {
                Requeue(series);
            }
        }

        protected override void ScanAllLibraries()
        {
            _lanraragiService.ScanAllLibraries(Settings);
        }

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();
            failures.AddIfNotNull(_lanraragiService.Test(Settings));

            if (failures.Empty())
            {
                var series = _seriesService.GetAllSeries().Where(s => Definition.Tags.Empty() || Definition.Tags.Intersect(s.Tags).Any()).ToList();
                var folderSeries = _lanraragiService.GetComicFolderSeries(series);

                if (folderSeries.Any())
                {
                    failures.Add(new NzbDroneValidationFailure(string.Empty, _localizationService.GetLocalizedString("NotificationsLANraragiValidationComicFolders", new Dictionary<string, object> { { "count", folderSeries.Count } }))
                    {
                        IsWarning = true
                    });
                }
            }

            return new NzbDroneValidationResult(failures);
        }
    }
}
