using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Releases;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class ReleaseDateSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;
        private readonly IReleaseProfileService _releaseProfileService;
        private readonly ITermMatcherService _termMatcherService;

        public ReleaseDateSpecification(ITermMatcherService termMatcherService, IReleaseProfileService releaseProfileService, Logger logger)
        {
            _logger = logger;
            _releaseProfileService = releaseProfileService;
            _termMatcherService = termMatcherService;
        }

        public SpecificationPriority Priority => SpecificationPriority.Database;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteChapter subject, ReleaseDecisionInformation information)
        {
            _logger.Debug("Checking if release meets release date restrictions: {0}", subject);

            var releaseProfiles = _releaseProfileService.EnabledForTags(subject.Series.Tags, subject.Release.IndexerId);

            if (releaseProfiles.Empty())
            {
                _logger.Debug("No Release Profile, accepting");
                return DownloadSpecDecision.Accept();
            }

            var bestProfile = releaseProfiles
                .OrderByDescending(p => p.ReleaseDateRestriction ? 1 : 0)
                .ThenByDescending(p => p.ReleaseDateGracePeriod)
                .First();

            if (!bestProfile.ReleaseDateRestriction)
            {
                _logger.Debug("Release Profile does not prevent grabbing before release date, accepting");
                return DownloadSpecDecision.Accept();
            }

            var publishDate = subject.Release.PublishDate;
            var gracePeriod = bestProfile.ReleaseDateGracePeriod;

            foreach (var chapter in subject.Chapters)
            {
                var releaseDate = chapter.ReleaseDateUtc;

                if (!releaseDate.HasValue)
                {
                    _logger.Debug("No release date available, rejecting");
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.BeforeReleaseDate, "No release date available");
                }

                var adjustedReleaseDate = releaseDate.Value.AddDays(gracePeriod);

                if (publishDate < adjustedReleaseDate)
                {
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.BeforeReleaseDate, "Release date {0} is before adjusted release date of {1} (Chapter Release Date: {2}. Grace period {3} days)", publishDate, adjustedReleaseDate, releaseDate, gracePeriod);
                }
            }

            _logger.Debug("All chapters within release date limitations, allowing");
            return DownloadSpecDecision.Accept();
        }

        private ReleaseProfile FindBestProfile(List<ReleaseProfile> releaseProfiles)
        {
            return releaseProfiles
                .OrderBy(p => p.ReleaseDateRestriction ? 0 : 1)
                .ThenBy(p => p.ReleaseDateGracePeriod)
                .ThenBy(p => p.ReleaseDateRestriction ? 0 : 1)
                .FirstOrDefault();
        }
    }
}
