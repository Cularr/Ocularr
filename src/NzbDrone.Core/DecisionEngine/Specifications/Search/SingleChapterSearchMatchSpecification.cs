using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications.Search
{
    public class SingleChapterSearchMatchSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public SingleChapterSearchMatchSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public DownloadSpecDecision IsSatisfiedBy(RemoteWork remoteWork, ReleaseDecisionInformation information)
        {
            var searchCriteria = information.SearchCriteria;

            if (searchCriteria == null)
            {
                return DownloadSpecDecision.Accept();
            }

            if (searchCriteria is SingleChapterSearchCriteria singleChapterSpec)
            {
                return IsSatisfiedBy(remoteWork, singleChapterSpec);
            }

            if (searchCriteria is SequentialChapterSearchCriteria sequentialChapterSpec)
            {
                return IsSatisfiedBy(remoteWork, sequentialChapterSpec);
            }

            return DownloadSpecDecision.Accept();
        }

        private DownloadSpecDecision IsSatisfiedBy(RemoteWork remoteWork, SingleChapterSearchCriteria singleChapterSpec)
        {
            var parsedWorkInfo = remoteWork.ParsedWorkInfo;
            var absoluteOnly = !parsedWorkInfo.ChapterNumbers.Any() && parsedWorkInfo.VolumeNumbers.FirstOrDefault() == 0 && parsedWorkInfo.AbsoluteChapterNumbers?.Any() == true;
            var chapterNumbers = parsedWorkInfo.GetMappedNumbers(parsedWorkInfo.ChapterNumbers.Any() ? parsedWorkInfo.ChapterNumbers : parsedWorkInfo.AbsoluteChapterNumbers ?? [], remoteWork.Works);

            if (parsedWorkInfo.PackSpans(singleChapterSpec.ChapterNumber))
            {
                return DownloadSpecDecision.Accept();
            }

            if (!absoluteOnly && !parsedWorkInfo.VolumeNumbers.Contains(singleChapterSpec.VolumeNumber))
            {
                _logger.Debug("Volume number does not match searched volume number, skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongVolume, "Wrong volume");
            }

            if (chapterNumbers.Empty())
            {
                _logger.Debug("Full volume result during single chapter search, skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.FullVolume, "Full volume pack");
            }

            if (!chapterNumbers.Contains(singleChapterSpec.ChapterNumber))
            {
                _logger.Debug("Chapter number does not match searched chapter number, skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongChapter, "Wrong chapter");
            }

            return DownloadSpecDecision.Accept();
        }

        private DownloadSpecDecision IsSatisfiedBy(RemoteWork remoteWork, SequentialChapterSearchCriteria sequentialChapterSpec)
        {
            if (remoteWork.ParsedWorkInfo.FullVolume && !sequentialChapterSpec.IsVolumeSearch &&
                !remoteWork.ParsedWorkInfo.PackSpans(sequentialChapterSpec.ChapterNumber))
            {
                _logger.Debug("Full volume result during single chapter search, skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.FullVolume, "Full volume pack");
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
