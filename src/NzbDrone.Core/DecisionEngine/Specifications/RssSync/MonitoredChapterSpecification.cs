using System.Linq;
using NLog;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications.RssSync
{
    public class MonitoredChapterSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public MonitoredChapterSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteChapter subject, ReleaseDecisionInformation information)
        {
            if (information.SearchCriteria is { MonitoredChaptersOnly: false })
            {
                _logger.Debug("Skipping monitored check during search");
                return DownloadSpecDecision.Accept();
            }

            if (!subject.Series.Monitored)
            {
                _logger.Debug("{0} is present in the DB but not tracked. Rejecting", subject.Series);
                return DownloadSpecDecision.Reject(DownloadRejectionReason.SeriesNotMonitored, "Series is not monitored");
            }

            var monitoredCount = subject.Chapters.Count(chapter => chapter.Monitored);
            if (monitoredCount == subject.Chapters.Count)
            {
                return DownloadSpecDecision.Accept();
            }

            if (subject.Chapters.Count == 1)
            {
                _logger.Debug("Chapter is not monitored. Rejecting", monitoredCount, subject.Chapters.Count);
                return DownloadSpecDecision.Reject(DownloadRejectionReason.ChapterNotMonitored, "Chapter is not monitored");
            }

            if (monitoredCount == 0)
            {
                _logger.Debug("No chapters in the release are monitored. Rejecting", monitoredCount, subject.Chapters.Count);
            }
            else
            {
                _logger.Debug("Only {0}/{1} chapters in the release are monitored. Rejecting", monitoredCount, subject.Chapters.Count);
            }

            return DownloadSpecDecision.Reject(DownloadRejectionReason.ChapterNotMonitored, "One or more chapters is not monitored");
        }
    }
}
