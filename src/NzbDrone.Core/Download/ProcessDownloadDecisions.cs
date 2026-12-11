using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download.Clients;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Download
{
    public interface IProcessDownloadDecisions
    {
        Task<ProcessedDecisions> ProcessDecisions(List<DownloadDecision> decisions);
        Task<ProcessedDecisionResult> ProcessDecision(DownloadDecision decision, int? downloadClientId);
    }

    public class ProcessDownloadDecisions : IProcessDownloadDecisions
    {
        private readonly IDownloadService _downloadService;
        private readonly IPrioritizeDownloadDecision _prioritizeDownloadDecision;
        private readonly IPendingReleaseService _pendingReleaseService;
        private readonly IWorkService _workService;
        private readonly IUpgradableSpecification _upgradableSpecification;
        private readonly ICustomFormatCalculationService _formatService;
        private readonly IConfigService _configService;
        private readonly Logger _logger;

        public ProcessDownloadDecisions(IDownloadService downloadService,
                                        IPrioritizeDownloadDecision prioritizeDownloadDecision,
                                        IPendingReleaseService pendingReleaseService,
                                        IWorkService workService,
                                        IUpgradableSpecification upgradableSpecification,
                                        ICustomFormatCalculationService formatService,
                                        IConfigService configService,
                                        Logger logger)
        {
            _downloadService = downloadService;
            _prioritizeDownloadDecision = prioritizeDownloadDecision;
            _pendingReleaseService = pendingReleaseService;
            _workService = workService;
            _upgradableSpecification = upgradableSpecification;
            _formatService = formatService;
            _configService = configService;
            _logger = logger;
        }

        public async Task<ProcessedDecisions> ProcessDecisions(List<DownloadDecision> decisions)
        {
            var qualifiedReports = GetQualifiedReports(decisions);
            var prioritizedDecisions = _prioritizeDownloadDecision.PrioritizeDecisions(qualifiedReports);
            var grabbed = new List<DownloadDecision>();
            var pending = new List<DownloadDecision>();
            var rejected = decisions.Where(d => d.Rejected).ToList();

            var pendingAddQueue = new List<Tuple<DownloadDecision, PendingReleaseReason>>();

            var failedProtocols = new HashSet<DownloadProtocol>();

            foreach (var report in prioritizedDecisions)
            {
                var downloadProtocol = report.RemoteWork.Release.DownloadProtocol;

                // Skip if already grabbed
                if (IsChapterProcessed(grabbed, report))
                {
                    continue;
                }

                if (report.TemporarilyRejected)
                {
                    PreparePending(pendingAddQueue, grabbed, pending, report, PendingReleaseReason.Delay);
                    continue;
                }

                if (failedProtocols.Contains(downloadProtocol))
                {
                    PreparePending(pendingAddQueue, grabbed, pending, report, PendingReleaseReason.DownloadClientUnavailable);
                    continue;
                }

                var result = await ProcessDecisionInternal(report);

                switch (result)
                {
                    case ProcessedDecisionResult.Grabbed:
                        {
                            grabbed.Add(report);
                            break;
                        }

                    case ProcessedDecisionResult.Pending:
                        {
                            PreparePending(pendingAddQueue, grabbed, pending, report, PendingReleaseReason.Delay);
                            break;
                        }

                    case ProcessedDecisionResult.Rejected:
                        {
                            rejected.Add(report);
                            break;
                        }

                    case ProcessedDecisionResult.Failed:
                        {
                            PreparePending(pendingAddQueue, grabbed, pending, report, PendingReleaseReason.DownloadClientUnavailable);

                            failedProtocols.Add(downloadProtocol);

                            break;
                        }

                    case ProcessedDecisionResult.Skipped:
                        {
                            break;
                        }
                }
            }

            if (pendingAddQueue.Any())
            {
                _pendingReleaseService.AddMany(pendingAddQueue);
            }

            return new ProcessedDecisions(grabbed, pending, rejected);
        }

        public async Task<ProcessedDecisionResult> ProcessDecision(DownloadDecision decision, int? downloadClientId)
        {
            if (decision == null)
            {
                return ProcessedDecisionResult.Skipped;
            }

            if (!IsQualifiedReport(decision))
            {
                return ProcessedDecisionResult.Rejected;
            }

            if (decision.TemporarilyRejected)
            {
                _pendingReleaseService.Add(decision, PendingReleaseReason.Delay);

                return ProcessedDecisionResult.Pending;
            }

            var result = await ProcessDecisionInternal(decision, downloadClientId);

            if (result == ProcessedDecisionResult.Failed)
            {
                _pendingReleaseService.Add(decision, PendingReleaseReason.DownloadClientUnavailable);
            }

            return result;
        }

        internal List<DownloadDecision> GetQualifiedReports(IEnumerable<DownloadDecision> decisions)
        {
            return decisions.Where(IsQualifiedReport).ToList();
        }

        internal bool IsQualifiedReport(DownloadDecision decision)
        {
            // Process both approved and temporarily rejected
            return (decision.Approved || decision.TemporarilyRejected) && decision.RemoteWork.Works.Any();
        }

        private bool IsChapterProcessed(List<DownloadDecision> decisions, DownloadDecision report)
        {
            var sameSeries = decisions.Where(d => d.RemoteWork.Series.Id == report.RemoteWork.Series.Id).ToList();
            var otherSeries = decisions.Where(d => d.RemoteWork.Series.Id != report.RemoteWork.Series.Id).ToList();

            if (otherSeries.Any())
            {
                var sharedWorks = _workService.GetSharedSeriesWorks(report.RemoteWork);

                if (otherSeries.Any(d => report.RemoteWork.ChapterPartInfo?.IsOtherChapterPart(d.RemoteWork.ChapterPartInfo) != true &&
                                         sharedWorks.Overlaps(d.RemoteWork.Works, report.RemoteWork.Works) &&
                                         !IsWantedUpgrade(d.RemoteWork, report.RemoteWork)))
                {
                    return true;
                }
            }

            if (sameSeries.Empty())
            {
                return false;
            }

            var seriesWorks = report.RemoteWork.SeriesWorks ?? _workService.GetSeriesWorks(report.RemoteWork.Series.Id);

            return sameSeries.Any(d => report.RemoteWork.ChapterPartInfo?.IsOtherChapterPart(d.RemoteWork.ChapterPartInfo) != true && seriesWorks.Overlaps(d.RemoteWork.Works, report.RemoteWork.Works));
        }

        private bool IsWantedUpgrade(RemoteWork processed, RemoteWork subject)
        {
            var profile = subject.Series.QualityProfile.Value;
            var formats = _formatService.ParseCustomFormat(processed, processed.Release?.Size ?? 0, subject.Series);

            return _upgradableSpecification.CutoffNotMet(profile, processed.ParsedWorkInfo.Quality, formats, subject.ParsedWorkInfo.Quality) &&
                   _upgradableSpecification.IsUpgradable(profile, processed.ParsedWorkInfo.Quality, formats, subject.ParsedWorkInfo.Quality, subject.CustomFormats) == UpgradeableRejectReason.None &&
                   !(_upgradableSpecification.IsRevisionUpgrade(processed.ParsedWorkInfo.Quality, subject.ParsedWorkInfo.Quality) && _configService.DownloadPropersAndRepacks == ProperDownloadTypes.DoNotUpgrade);
        }

        private void PreparePending(List<Tuple<DownloadDecision, PendingReleaseReason>> queue, List<DownloadDecision> grabbed, List<DownloadDecision> pending, DownloadDecision report, PendingReleaseReason reason)
        {
            // If a release was already grabbed with matching chapters we should store it as a fallback
            // and filter it out the next time it is processed.
            // If a higher quality release failed to add to the download client, but a lower quality release
            // was sent to another client we still list it normally so it apparent that it'll grab next time.
            // Delayed is treated the same, but only the first is listed the subsequent items as stored as Fallback.

            if (IsChapterProcessed(grabbed, report) ||
                IsChapterProcessed(pending, report))
            {
                reason = PendingReleaseReason.Fallback;
            }

            queue.Add(Tuple.Create(report, reason));
            pending.Add(report);
        }

        private async Task<ProcessedDecisionResult> ProcessDecisionInternal(DownloadDecision decision, int? downloadClientId = null)
        {
            var remoteWork = decision.RemoteWork;
            var remoteIndexer = remoteWork.Release.Indexer;

            try
            {
                _logger.Trace("Grabbing release '{0}' from Indexer {1} at priority {2}.", remoteWork, remoteIndexer, remoteWork.Release.IndexerPriority);
                await _downloadService.DownloadReport(remoteWork, downloadClientId);

                return ProcessedDecisionResult.Grabbed;
            }
            catch (ReleaseUnavailableException)
            {
                _logger.Warn("Failed to download release '{0}' from Indexer {1}. Release not available", remoteWork, remoteIndexer);
                return ProcessedDecisionResult.Rejected;
            }
            catch (Exception ex)
            {
                if (ex is DownloadClientUnavailableException || ex is DownloadClientAuthenticationException)
                {
                    _logger.Debug(ex, "Failed to send release '{0}' from Indexer {1} to download client, storing until later.", remoteWork, remoteIndexer);
                    return ProcessedDecisionResult.Failed;
                }
                else
                {
                    _logger.Warn(ex, "Couldn't add release '{0}' from Indexer {1} to download queue.", remoteWork, remoteIndexer);
                    return ProcessedDecisionResult.Skipped;
                }
            }
        }
    }
}
