using System.Collections.Generic;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Notifications.Kavita
{
    public class Kavita : LibraryScanNotificationBase<KavitaSettings>
    {
        private readonly IKavitaService _kavitaService;

        public Kavita(IKavitaService kavitaService, ICacheManager cacheManager, Logger logger)
            : base(cacheManager, logger)
        {
            _kavitaService = kavitaService;
        }

        public override string Link => "https://www.kavitareader.com/";
        public override string Name => "Kavita";

        protected override void Scan(Series series)
        {
            _kavitaService.Scan(Settings, series);
        }

        protected override void ScanAllLibraries()
        {
            _kavitaService.ScanAllLibraries(Settings);
        }

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();
            failures.AddIfNotNull(_kavitaService.Test(Settings));
            return new ValidationResult(failures);
        }
    }
}
