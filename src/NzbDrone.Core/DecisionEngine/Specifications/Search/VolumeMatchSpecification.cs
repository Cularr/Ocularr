using NLog;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications.Search
{
    public class VolumeMatchSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;
        private readonly ISceneMappingService _sceneMappingService;

        public VolumeMatchSpecification(ISceneMappingService sceneMappingService, Logger logger)
        {
            _logger = logger;
            _sceneMappingService = sceneMappingService;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public DownloadSpecDecision IsSatisfiedBy(RemoteEpisode remoteEpisode, ReleaseDecisionInformation information)
        {
            if (information.SearchCriteria == null)
            {
                return DownloadSpecDecision.Accept();
            }

            var singleEpisodeSpec = information.SearchCriteria as VolumeSearchCriteria;

            if (singleEpisodeSpec == null)
            {
                return DownloadSpecDecision.Accept();
            }

            var volumeNumber = remoteEpisode.ParsedEpisodeInfo.VolumeNumber ?? remoteEpisode.MappedVolumeNumber;

            if (singleEpisodeSpec.VolumeNumber != volumeNumber)
            {
                _logger.Debug("Volume number does not match searched volume number, skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongVolume, "Wrong volume");
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
