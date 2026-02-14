using NLog;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class MultiVolumeSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public MultiVolumeSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        // TODO: Could be favourable to allow multi-volume releases.
        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteChapter subject, ReleaseDecisionInformation information)
        {
            if (subject.ParsedChapterInfo.IsMultiVolume)
            {
                _logger.Debug("Multi-volume release {0} rejected. Not supported", subject.Release.Title);
                return DownloadSpecDecision.Reject(DownloadRejectionReason.MultiVolume, "Multi-volume releases are not supported");
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
