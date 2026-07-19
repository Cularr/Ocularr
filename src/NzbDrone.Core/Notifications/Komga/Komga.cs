using System.Collections.Generic;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Notifications.Komga
{
    public class Komga : LibraryScanNotificationBase<KomgaSettings>
    {
        private readonly IKomgaService _komgaService;

        public Komga(IKomgaService komgaService, ICacheManager cacheManager, Logger logger)
            : base(cacheManager, logger)
        {
            _komgaService = komgaService;
        }

        public override string Link => "https://komga.org/";
        public override string Name => "Komga";

        protected override void Scan(Series series) => _komgaService.Scan(Settings, series);

        protected override void ScanAllLibraries() => _komgaService.ScanAllLibraries(Settings);

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();
            failures.AddIfNotNull(_komgaService.Test(Settings));
            return new ValidationResult(failures);
        }
    }
}
