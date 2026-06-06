using NLog;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class SameChaptersGrabSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly SameChaptersSpecification _sameChaptersSpecification;
        private readonly Logger _logger;

        public SameChaptersGrabSpecification(SameChaptersSpecification sameChaptersSpecification, Logger logger)
        {
            _sameChaptersSpecification = sameChaptersSpecification;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteWork subject, ReleaseDecisionInformation information)
        {
            if (subject.Series.QualityProfile.Value.PartialUpgradeAllowed || _sameChaptersSpecification.IsSatisfiedBy(subject.Works))
            {
                return DownloadSpecDecision.Accept();
            }

            _logger.Debug("Chapter file on disk contains more chapters than this release contains");
            return DownloadSpecDecision.Reject(DownloadRejectionReason.ExistingFileHasMoreChapters, "Chapter file on disk contains more chapters than this release contains");
        }
    }
}
