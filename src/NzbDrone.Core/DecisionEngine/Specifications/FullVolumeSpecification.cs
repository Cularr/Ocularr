using System;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Releases;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class FullVolumeSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly IReleaseProfileService _releaseProfileService;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public FullVolumeSpecification(IReleaseProfileService releaseProfileService, IWorkService workService, Logger logger)
        {
            _releaseProfileService = releaseProfileService;
            _workService = workService;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteWork subject, ReleaseDecisionInformation information)
        {
            if (subject.ParsedWorkInfo.FullVolume && !AllowedWithoutAllChaptersReleased(subject))
            {
                _logger.Debug("Checking if all chapters in full volume release have released. {0}", subject.Release.Title);

                var chapters = _workService.GetCoverage(subject.Works).Units.Select(u => u.Work);

                if (chapters.Any(e => !e.ReleaseDateUtc.HasValue || e.ReleaseDateUtc.Value.After(DateTime.UtcNow.AddHours(24))))
                {
                    _logger.Debug("Full volume release {0} rejected. All chapters haven't released yet.", subject.Release.Title);
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.FullVolumeNotReleased, "Full volume release rejected. All chapters haven't released yet.");
                }
            }

            return DownloadSpecDecision.Accept();
        }

        private bool AllowedWithoutAllChaptersReleased(RemoteWork subject)
        {
            var releaseProfiles = _releaseProfileService.EnabledForTags(subject.Series.Tags, subject.Release.IndexerId);

            if (releaseProfiles.Empty())
            {
                return false;
            }

            // If multiple Release Profiles apply, the most restrictive one (i.e. the one that still
            // requires all chapters to have released) wins.
            var bestProfile = releaseProfiles.OrderBy(p => p.AllowVolumePackWithoutAllChaptersReleased).First();

            return bestProfile.AllowVolumePackWithoutAllChaptersReleased;
        }
    }
}
