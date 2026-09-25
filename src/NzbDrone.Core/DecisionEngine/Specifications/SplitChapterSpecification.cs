using NLog;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class SplitChapterSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public SplitChapterSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteChapter subject, ReleaseDecisionInformation information)
        {
            if (subject.ParsedChapterInfo.IsSplitChapter)
            {
                _logger.Debug("Split chapter release {0} rejected. Not supported", subject.Release.Title);
                return DownloadSpecDecision.Reject(DownloadRejectionReason.SplitChapter, "Split chapter releases are not supported");
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
