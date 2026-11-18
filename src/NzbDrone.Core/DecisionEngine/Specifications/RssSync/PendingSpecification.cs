using System.Linq;
using NLog;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.DecisionEngine.Specifications.RssSync
{
    public class PendingSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly IPendingReleaseService _pendingReleaseService;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public PendingSpecification(IPendingReleaseService pendingReleaseService,
                                  IWorkService workService,
                                  Logger logger)
        {
            _pendingReleaseService = pendingReleaseService;
            _workService = workService;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Database;
        public RejectionType Type => RejectionType.Temporary;

        public DownloadSpecDecision IsSatisfiedBy(RemoteWork subject, ReleaseDecisionInformation information)
        {
            // Skip this check for RSS sync and interactive searches,

            if (subject.ReleaseSource == ReleaseSourceType.Rss)
            {
                return DownloadSpecDecision.Accept();
            }

            if (information.SearchCriteria is { UserInvokedSearch: true })
            {
                _logger.Debug("Ignoring delay for user invoked search");
                return DownloadSpecDecision.Accept();
            }

            var pending = _pendingReleaseService.GetPendingQueue().Where(q => q.RemoteWork?.Series != null).ToList();
            var sharedWorks = pending.Any() ? _workService.GetSharedSeriesWorks(subject) : null;

            var matchingChapter = pending.Where(q => sharedWorks.Overlaps(q.RemoteWork.Works, subject.Works))
                                       .ToList();

            if (matchingChapter.Any())
            {
                _logger.Debug("Release containing at least one matching chapter is already pending. Delaying pushed release");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.MinimumAgeDelayPushed, "Release containing at least one matching chapter is already pending, delaying pushed release");
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
