using System.Linq;
using NLog;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications.Search
{
    public class SingleChapterSearchMatchSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;
        private readonly ISceneMappingService _sceneMappingService;

        public SingleChapterSearchMatchSpecification(ISceneMappingService sceneMappingService, Logger logger)
        {
            _logger = logger;
            _sceneMappingService = sceneMappingService;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public DownloadSpecDecision IsSatisfiedBy(RemoteChapter remoteChapter, ReleaseDecisionInformation information)
        {
            var searchCriteria = information.SearchCriteria;

            if (searchCriteria == null)
            {
                return DownloadSpecDecision.Accept();
            }

            if (searchCriteria is SingleChapterSearchCriteria singleChapterSpec)
            {
                return IsSatisfiedBy(remoteChapter, singleChapterSpec);
            }

            if (searchCriteria is SequentialChapterSearchCriteria sequentialChapterSpec)
            {
                return IsSatisfiedBy(remoteChapter, sequentialChapterSpec);
            }

            return DownloadSpecDecision.Accept();
        }

        private DownloadSpecDecision IsSatisfiedBy(RemoteChapter remoteChapter, SingleChapterSearchCriteria singleChapterSpec)
        {
            if (singleChapterSpec.VolumeNumber != remoteChapter.ParsedChapterInfo.VolumeNumber)
            {
                _logger.Debug("Volume number does not match searched volume number, skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongVolume, "Wrong volume");
            }

            if (!remoteChapter.ParsedChapterInfo.ChapterNumbers.Any())
            {
                _logger.Debug("Full volume result during single chapter search, skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.FullVolume, "Full volume pack");
            }

            if (!remoteChapter.ParsedChapterInfo.ChapterNumbers.Contains(singleChapterSpec.ChapterNumber))
            {
                _logger.Debug("Chapter number does not match searched chapter number, skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongChapter, "Wrong chapter");
            }

            return DownloadSpecDecision.Accept();
        }

        private DownloadSpecDecision IsSatisfiedBy(RemoteChapter remoteChapter, SequentialChapterSearchCriteria sequentialChapterSpec)
        {
            if (remoteChapter.ParsedChapterInfo.FullVolume && !sequentialChapterSpec.IsVolumeSearch)
            {
                _logger.Debug("Full volume result during single chapter search, skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.FullVolume, "Full volume pack");
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
