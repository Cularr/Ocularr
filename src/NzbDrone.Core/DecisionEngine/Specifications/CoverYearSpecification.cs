using System.Linq;
using NLog;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class CoverYearSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public CoverYearSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteWork subject, ReleaseDecisionInformation information)
        {
            if (!CoverYearMatcher.Applies(subject.ParsedWorkInfo, subject.Series))
            {
                return DownloadSpecDecision.Accept();
            }

            var coverYear = subject.ParsedWorkInfo.CoverYear.Value;
            var releaseYears = CoverYearMatcher.ReleaseYears(subject.Works).ToList();

            if (CoverYearMatcher.FitsSeries(coverYear, subject.Series) || releaseYears.Count == 0 || releaseYears.Any(y => CoverYearMatcher.FitsReleaseYear(coverYear, y)))
            {
                return DownloadSpecDecision.Accept();
            }

            _logger.Debug("Cover year {0} does not fit {1} released in {2}, rejecting.", coverYear, subject.Series, string.Join(", ", releaseYears.Distinct()));
            return DownloadSpecDecision.Reject(DownloadRejectionReason.CoverYearMismatch, "Cover year {0} is from another run of {1}", coverYear, subject.Series.Title);
        }
    }
}
