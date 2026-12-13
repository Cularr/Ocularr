using NLog;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class MatchingEditionSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly IConfigService _configService;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public MatchingEditionSpecification(IConfigService configService, IWorkService workService, Logger logger)
        {
            _configService = configService;
            _workService = workService;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteWork subject, ReleaseDecisionInformation information)
        {
            if (_configService.EditionImportMode != EditionImportMode.MatchingEdition)
            {
                return DownloadSpecDecision.Accept();
            }

            var seriesWorks = subject.SeriesWorks ?? _workService.GetSeriesWorks(subject.Series.Id);

            if (seriesWorks.FitsMatchingEdition(subject.Series, subject.ToEditionInfo(), subject.Works))
            {
                return DownloadSpecDecision.Accept();
            }

            _logger.Debug("No edition matches the ISBN or language of {0}", subject.Release.Title);

            return DownloadSpecDecision.Reject(DownloadRejectionReason.NoMatchingEdition, "No matching edition for this release");
        }
    }
}
