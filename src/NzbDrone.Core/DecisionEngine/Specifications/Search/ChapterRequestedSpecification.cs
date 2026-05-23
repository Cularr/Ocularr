using System.Linq;
using NLog;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications.Search
{
    public class ChapterRequestedSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public ChapterRequestedSpecification(Logger logger)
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

            var criteriaChapters = information.SearchCriteria.Works.Select(v => v.Id).ToList();
            var remoteWorks = remoteWork.Works.Select(v => v.Id).ToList();

            if (!criteriaChapters.Intersect(remoteWorks).Any())
            {
                _logger.Debug("Release rejected since the chapter wasn't requested: {0}", remoteWork.ParsedWorkInfo);

                if (remoteWorks.Any())
                {
                    var chapters = remoteWork.Works.OrderBy(v => v.VolumeNumber).ThenBy(v => v.Number).ToList();

                    if (chapters.Count > 1)
                    {
                        return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongChapter, $"Chapter wasn't requested: {chapters.First().VolumeNumber}x{chapters.First().Number}-{chapters.Last().Number}");
                    }
                    else
                    {
                        return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongChapter, $"Chapter wasn't requested: {chapters.First().VolumeNumber}x{chapters.First().Number}");
                    }
                }
                else
                {
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongChapter, "Chapter wasn't requested");
                }
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
