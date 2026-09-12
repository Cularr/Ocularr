using NLog;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Delay;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class ProtocolSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly IDelayProfileService _delayProfileService;
        private readonly Logger _logger;

        public ProtocolSpecification(IDelayProfileService delayProfileService,
                                     Logger logger)
        {
            _delayProfileService = delayProfileService;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteWork subject, ReleaseDecisionInformation information)
        {
            var delayProfile = _delayProfileService.BestForTags(subject.Series.Tags);

            var protocol = subject.Release.DownloadProtocol;

            if (!delayProfile.IsAllowedProtocol(protocol))
            {
                _logger.Debug("[{0}] {1} is not enabled for this series", subject.Release.Title, protocol);
                return DownloadSpecDecision.Reject(DownloadRejectionReason.ProtocolDisabled, $"{protocol} is not enabled for this series");
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
