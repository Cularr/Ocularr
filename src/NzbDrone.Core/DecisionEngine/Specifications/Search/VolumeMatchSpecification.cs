using System.Linq;
using NLog;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications.Search
{
    public class VolumeMatchSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public VolumeMatchSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public DownloadSpecDecision IsSatisfiedBy(RemoteWork remoteWork, ReleaseDecisionInformation information)
        {
            if (information.SearchCriteria == null)
            {
                return DownloadSpecDecision.Accept();
            }

            var singleChapterSpec = information.SearchCriteria as VolumeSearchCriteria;

            if (singleChapterSpec == null)
            {
                return DownloadSpecDecision.Accept();
            }

            var volumeNumber = remoteWork.ParsedWorkInfo.VolumeNumber;

            if (remoteWork.ParsedWorkInfo.IsMultiVolume
                ? !remoteWork.ParsedWorkInfo.VolumeNumbers.Contains(singleChapterSpec.VolumeNumber)
                : singleChapterSpec.VolumeNumber != volumeNumber)
            {
                _logger.Debug("Volume number does not match searched volume number, skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongVolume, "Wrong volume");
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
