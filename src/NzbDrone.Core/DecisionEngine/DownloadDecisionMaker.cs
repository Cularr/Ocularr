using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download.Aggregation;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine
{
    public interface IMakeDownloadDecision
    {
        List<DownloadDecision> GetRssDecision(List<ReleaseInfo> reports, bool pushedRelease = false);
        List<DownloadDecision> GetSearchDecision(List<ReleaseInfo> reports, SearchCriteriaBase searchCriteriaBase);
    }

    public class DownloadDecisionMaker : IMakeDownloadDecision
    {
        private readonly IEnumerable<IDownloadDecisionEngineSpecification> _specifications;
        private readonly IParsingService _parsingService;
        private readonly ICustomFormatCalculationService _formatCalculator;
        private readonly IRemoteWorkAggregationService _aggregationService;
        private readonly Logger _logger;

        public DownloadDecisionMaker(IEnumerable<IDownloadDecisionEngineSpecification> specifications,
                                     IParsingService parsingService,
                                     ICustomFormatCalculationService formatService,
                                     IRemoteWorkAggregationService aggregationService,
                                     Logger logger)
        {
            _specifications = specifications;
            _parsingService = parsingService;
            _formatCalculator = formatService;
            _aggregationService = aggregationService;
            _logger = logger;
        }

        public List<DownloadDecision> GetRssDecision(List<ReleaseInfo> reports, bool pushedRelease = false)
        {
            return GetDecisions(reports, pushedRelease).ToList();
        }

        public List<DownloadDecision> GetSearchDecision(List<ReleaseInfo> reports, SearchCriteriaBase searchCriteriaBase)
        {
            return GetDecisions(reports, false, searchCriteriaBase).ToList();
        }

        private IEnumerable<DownloadDecision> GetDecisions(List<ReleaseInfo> reports, bool pushedRelease, SearchCriteriaBase searchCriteria = null)
        {
            if (reports.Any())
            {
                _logger.ProgressInfo("Processing {0} releases", reports.Count);
            }
            else
            {
                _logger.ProgressInfo("No results found");
            }

            var reportNumber = 1;

            foreach (var report in reports)
            {
                DownloadDecision decision = null;
                ParsedWorkInfo parsedWorkInfo = null;
                _logger.ProgressTrace("Processing release {0}/{1}", reportNumber, reports.Count);
                _logger.Debug("Processing release '{0}' from '{1}'", report.Title, report.Indexer);

                try
                {
                    parsedWorkInfo = Parser.Parser.ParseTitle(report.Title);

                    if (parsedWorkInfo == null || parsedWorkInfo.IsPossibleSpecialChapter)
                    {
                        var specialChapterInfo = _parsingService.ParseSpecialChapterTitle(parsedWorkInfo, report.Title, report.ForeignSeriesId, searchCriteria);

                        if (specialChapterInfo != null)
                        {
                            parsedWorkInfo = specialChapterInfo;
                        }
                    }

                    if (parsedWorkInfo == null)
                    {
                        // Attempt to parse as a release that includes the volume title without a volume number
                        parsedWorkInfo = Parser.Parser.ParseVolumeTitle(report.Title);
                    }

                    UpscaleParser.RemapReleaseQuality(parsedWorkInfo);

                    if (parsedWorkInfo != null && !parsedWorkInfo.SeriesTitle.IsNullOrWhiteSpace())
                    {
                        parsedWorkInfo.FallbackLanguage ??= report.Languages?.FirstOrDefault(l => l != Language.Unknown);
                        var remoteWork = _parsingService.Map(parsedWorkInfo, report.ForeignSeriesId, searchCriteria, report.ExternalIds);
                        remoteWork.Release = report;
                        remoteWork.ReleaseSource = GetReleaseSource(pushedRelease, searchCriteria);

                        if (remoteWork.Series == null)
                        {
                            if (remoteWork.AmbiguousSeries.IsAmbiguous())
                            {
                                decision = new DownloadDecision(remoteWork, new DownloadRejection(DownloadRejectionReason.MultipleSeries, remoteWork.AmbiguousSeries.ToAmbiguousSeriesMessage()));
                            }
                            else
                            {
                                decision = new DownloadDecision(remoteWork, new DownloadRejection(DownloadRejectionReason.UnknownSeries, "Unknown Series"));
                            }
                        }
                        else if (remoteWork.Works.Empty())
                        {
                            decision = new DownloadDecision(remoteWork, new DownloadRejection(DownloadRejectionReason.UnknownChapter, "Unable to identify correct chapter(s) using release name"));
                        }
                        else
                        {
                            _aggregationService.Augment(remoteWork);

                            remoteWork.CustomFormats = _formatCalculator.ParseCustomFormat(remoteWork, remoteWork.Release.Size);
                            remoteWork.CustomFormatScore = remoteWork?.Series?.QualityProfile?.Value.CalculateCustomFormatScore(remoteWork.CustomFormats) ?? 0;

                            _logger.Trace("Custom Format Score of '{0}' [{1}] calculated for '{2}'", remoteWork.CustomFormatScore, remoteWork.CustomFormats?.ConcatToString(), report.Title);

                            remoteWork.DownloadAllowed = remoteWork.Works.Any();
                            decision = GetDecisionForReport(remoteWork, new ReleaseDecisionInformation(pushedRelease, searchCriteria));
                        }
                    }

                    if (searchCriteria != null)
                    {
                        if (parsedWorkInfo == null)
                        {
                            parsedWorkInfo = new ParsedWorkInfo
                            {
                                Languages = LanguageParser.ParseLanguages(report.Title),
                                Quality = QualityParser.ParseQuality(report.Title)
                            };
                        }

                        if (parsedWorkInfo.SeriesTitle.IsNullOrWhiteSpace())
                        {
                            var remoteWork = new RemoteWork
                            {
                                Release = report,
                                ReleaseSource = GetReleaseSource(pushedRelease, searchCriteria),
                                ParsedWorkInfo = parsedWorkInfo,
                                Languages = parsedWorkInfo.Languages,
                            };

                            decision = new DownloadDecision(remoteWork, new DownloadRejection(DownloadRejectionReason.UnableToParse, "Unable to parse release"));
                        }
                    }
                }
                catch (Exception e)
                {
                    _logger.Error(e, "Couldn't process release.");

                    parsedWorkInfo ??= new ParsedWorkInfo
                    {
                        Languages = LanguageParser.ParseLanguages(report.Title),
                        Quality = QualityParser.ParseQuality(report.Title)
                    };

                    var remoteWork = new RemoteWork
                    {
                        Release = report,
                        ReleaseSource = GetReleaseSource(pushedRelease, searchCriteria),
                        ParsedWorkInfo = parsedWorkInfo,
                        Languages = parsedWorkInfo.Languages,
                    };

                    decision = new DownloadDecision(remoteWork, new DownloadRejection(DownloadRejectionReason.Error, "Unexpected error processing release"));
                }

                reportNumber++;

                if (decision != null)
                {
                    if (decision.Rejections.Any())
                    {
                        _logger.Debug("Release '{0}' from '{1}' rejected for the following reasons: {2}", report.Title, report.Indexer, string.Join(", ", decision.Rejections));
                    }
                    else
                    {
                        _logger.Debug("Release '{0}' from '{1}' accepted", report.Title, report.Indexer);
                    }

                    yield return decision;
                }
            }
        }

        private DownloadDecision GetDecisionForReport(RemoteWork remoteWork, ReleaseDecisionInformation information)
        {
            var reasons = Array.Empty<DownloadRejection>();

            foreach (var specifications in _specifications.GroupBy(v => v.Priority).OrderBy(v => v.Key))
            {
                reasons = specifications.Select(c => EvaluateSpec(c, remoteWork, information))
                                        .Where(c => c != null)
                                        .ToArray();

                if (reasons.Any())
                {
                    break;
                }
            }

            return new DownloadDecision(remoteWork, reasons.ToArray());
        }

        private DownloadRejection EvaluateSpec(IDownloadDecisionEngineSpecification spec, RemoteWork remoteWork, ReleaseDecisionInformation information)
        {
            try
            {
                var result = spec.IsSatisfiedBy(remoteWork, information);

                if (!result.Accepted)
                {
                    return new DownloadRejection(result.Reason, result.Message, spec.Type);
                }
            }
            catch (Exception e)
            {
                e.Data.Add("report", remoteWork.Release.ToJson());
                e.Data.Add("parsed", remoteWork.ParsedWorkInfo.ToJson());
                _logger.Error(e, "Couldn't evaluate decision on {0}", remoteWork.Release.Title);
                return new DownloadRejection(DownloadRejectionReason.DecisionError, $"{spec.GetType().Name}: {e.Message}");
            }

            return null;
        }

        private ReleaseSourceType GetReleaseSource(bool pushedRelease, SearchCriteriaBase searchCriteria = null)
        {
            if (searchCriteria == null)
            {
                return pushedRelease ? ReleaseSourceType.ReleasePush : ReleaseSourceType.Rss;
            }

            if (searchCriteria.InteractiveSearch)
            {
                return ReleaseSourceType.InteractiveSearch;
            }
            else if (searchCriteria.UserInvokedSearch)
            {
                return ReleaseSourceType.UserInvokedSearch;
            }
            else
            {
                return ReleaseSourceType.Search;
            }
        }
    }
}
