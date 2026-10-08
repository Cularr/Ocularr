using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;

namespace NzbDrone.Core.HealthCheck.Checks
{
    [CheckOn(typeof(WorkFileIntegrityCheckedEvent))]
    [CheckOn(typeof(WorkFileDeletedEvent))]
    public class WorkFileIntegrityCheck : HealthCheckBase
    {
        private const int MaxListedFiles = 5;

        private readonly IWorkFileIntegrityService _workFileIntegrityService;

        public WorkFileIntegrityCheck(IWorkFileIntegrityService workFileIntegrityService, ILocalizationService localizationService)
            : base(localizationService)
        {
            _workFileIntegrityService = workFileIntegrityService;
        }

        public override HealthCheck Check()
        {
            var damagedFiles = _workFileIntegrityService.GetDamagedFiles();

            if (damagedFiles.Empty())
            {
                return new HealthCheck(GetType());
            }

            return new HealthCheck(GetType(),
                HealthCheckResult.Warning,
                HealthCheckReason.WorkFileIntegrity,
                _localizationService.GetLocalizedString("WorkFileIntegrityHealthCheckMessage", new Dictionary<string, object>
                {
                    { "count", damagedFiles.Count },
                    { "files", damagedFiles.Take(MaxListedFiles).Join(", ") }
                }),
                "#damaged-files");
        }
    }
}
