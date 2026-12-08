using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Identification
{
    public interface ISeriesIdentificationService
    {
        List<LocalSeriesGroup> Identify(List<string> paths, IdentificationConfig config);
        void Identify(LocalSeriesGroup group, IdentificationConfig config);
        void Decide(LocalSeriesGroup group, List<CandidateSeries> candidates);
        LocalSeriesGroup MatchNamedSeries(List<LocalSeriesGroup> groups, Comic.Series series);
        string FindTagConflict(LocalWorkEvidence file, Comic.Series series);
    }

    public class SeriesIdentificationService : ISeriesIdentificationService
    {
        public const double AutomaticThreshold = 0.15;
        public const double GapThreshold = 0.10;
        public const double ReviewThreshold = 0.35;
        public const double WorkThreshold = 0.40;
        public const double CorroborationThreshold = 0.25;

        private static readonly string[] WorkKeys = { "works", "unmatched_works" };

        private readonly IEvidenceReader _evidenceReader;
        private readonly IWorkGroupingService _workGroupingService;
        private readonly ISeriesCandidateService _seriesCandidateService;
        private readonly IEvidenceConsumerService _evidenceConsumerService;
        private readonly Logger _logger;

        public SeriesIdentificationService(IEvidenceReader evidenceReader,
                                           IWorkGroupingService workGroupingService,
                                           ISeriesCandidateService seriesCandidateService,
                                           IEvidenceConsumerService evidenceConsumerService,
                                           Logger logger)
        {
            _evidenceReader = evidenceReader;
            _workGroupingService = workGroupingService;
            _seriesCandidateService = seriesCandidateService;
            _evidenceConsumerService = evidenceConsumerService;
            _logger = logger;
        }

        public List<LocalSeriesGroup> Identify(List<string> paths, IdentificationConfig config)
        {
            var files = config.ForImport ? _evidenceReader.ReadForImport(paths) : _evidenceReader.Read(paths);
            var groups = _workGroupingService.GroupFiles(_evidenceConsumerService.Read(files, config.Purpose));

            groups.ForEach(g => Identify(g, config));
            groups.Where(g => _evidenceConsumerService.Recheck(g, config.Purpose)).ToList().ForEach(g => Identify(g, config));

            return groups;
        }

        public void Identify(LocalSeriesGroup group, IdentificationConfig config)
        {
            Decide(group, _seriesCandidateService.GetLibraryCandidates(group, config));
        }

        public LocalSeriesGroup MatchNamedSeries(List<LocalSeriesGroup> groups, Comic.Series series)
        {
            var candidate = _seriesCandidateService.GetCandidate(series);
            var match = new LocalSeriesGroup("name:" + series.Id, groups.SelectMany(g => g.Files).ToList())
            {
                Candidate = candidate,
                Decision = IdentificationDecision.Automatic
            };

            _seriesCandidateService.MapWorks(candidate, match.Files);

            foreach (var file in match.Files)
            {
                if (TagConflict(file, candidate, series.Title) is { } conflict)
                {
                    match.TagConflicts[file.Path] = conflict;
                }
            }

            return match;
        }

        public string FindTagConflict(LocalWorkEvidence file, Comic.Series series)
        {
            return file == null ? null : TagConflict(file, _seriesCandidateService.GetCandidate(series), series.Title);
        }

        private static string TagConflict(LocalWorkEvidence file, CandidateSeries candidate, string seriesTitle)
        {
            var ids = SeriesDistanceCalculator.IdAgreement(file.Links, candidate);

            if (ids.HasValue)
            {
                return ids.Value ? null : $"Tag links ({string.Join(", ", file.Links.Select(l => l.ExternalId.IsNullOrWhiteSpace() ? l.Url : $"{l.Name} {l.ExternalId}"))}) belong to another series than \"{seriesTitle}\"";
            }

            return file.HasTagSeries && TagTitleDistance(file, candidate.Titles) > CorroborationThreshold ? $"{file.SeriesTitleSource ?? "Tag"} series \"{file.SeriesTitle}\" doesn't match \"{seriesTitle}\"" : null;
        }

        public void Decide(LocalSeriesGroup group, List<CandidateSeries> candidates)
        {
            var scored = candidates.Select(c => new CandidateScore(c, SeriesDistanceCalculator.SeriesDistance(group.Files, c)))
                                   .OrderBy(s => s.Distance.NormalizedDistance())
                                   .ToList();

            group.Reasons = new List<string>();

            if (scored.Count == 0)
            {
                group.Candidate = null;
                group.Distance = null;
                group.Decision = IdentificationDecision.Unknown;
                group.Reasons.Add("no matching series");
                LogCase(group, candidates);

                return;
            }

            var best = scored[0];
            var runnerUp = scored.Skip(1).FirstOrDefault();
            var distance = best.Distance.NormalizedDistance();

            group.Candidate = best.Candidate;
            group.Distance = best.Distance;
            group.WorkDistances = SeriesMatchReasons.WorkDistances(group);
            group.Reasons.AddRange(SeriesMatchReasons.Describe(group));

            var gap = runnerUp.Candidate == null || runnerUp.Distance.NormalizedDistance() - distance >= GapThreshold;
            var corroborated = IsCorroborated(group);
            var disagree = TagsDisagreeWithFileName(group.Files, best.Candidate);
            var yearConflict = SeriesDistanceCalculator.StartYearConflicts(group.Files, best.Candidate.Series);

            group.Ambiguous = !gap || disagree;

            if (disagree)
            {
                group.Reasons.Add("tags and file name name different series");
            }

            if (!gap)
            {
                group.Reasons.Add($"second series equally close: {runnerUp.Candidate.Series.Title}");
            }

            if (yearConflict)
            {
                group.Reasons.Add($"start year {SeriesDistanceCalculator.StartYear(group.Files)} vs {best.Candidate.Series.Year}");
            }

            if (best.Candidate.Excluded)
            {
                group.Reasons.Add("series is excluded");
            }

            var coverYearConflict = group.Files.Select(f => SeriesMatchReasons.CoverYearConflict(group, f.Path)).FirstOrDefault(c => c != null);

            if (coverYearConflict != null && !group.Reasons.Contains(coverYearConflict))
            {
                group.Reasons.Add(coverYearConflict);
            }

            if (!corroborated)
            {
                group.Reasons.Add("no second agreeing fact");
            }

            if (best.Distance.NormalizedDistanceExcluding(WorkKeys) > ReviewThreshold)
            {
                group.Decision = IdentificationDecision.Unknown;
            }
            else if (distance <= AutomaticThreshold && gap && corroborated && !disagree && !yearConflict && coverYearConflict == null && !best.Candidate.Excluded)
            {
                group.Decision = IdentificationDecision.Automatic;
            }
            else
            {
                group.Decision = IdentificationDecision.NeedsReview;
            }

            LogCase(group, candidates);
        }

        private static bool IsCorroborated(LocalSeriesGroup group)
        {
            var distance = group.Distance;

            if (distance.MaxPenalty("series_id") == 0)
            {
                return true;
            }

            var title = distance.MaxPenalty("title") ?? 1.0;

            if (group.Files.Any(f => f.HasTags))
            {
                return title < CorroborationThreshold &&
                       (new[] { "creators", "publisher", "year" }.Any(k => distance.MaxPenalty(k) < CorroborationThreshold) ||
                        PageCountsAgree(group, p => p < CorroborationThreshold));
            }

            return title == 0 && (distance.MaxPenalty("year") == 0 || PageCountsAgree(group, p => p == 0));
        }

        private static bool PageCountsAgree(LocalSeriesGroup group, System.Func<double, bool> agrees)
        {
            var counted = group.WorkDistances.Values.Select(d => d.MaxPenalty("page_count")).Where(p => p.HasValue).ToList();

            return counted.Count > 0 && counted.Count(p => agrees(p.Value)) * 2 >= counted.Count;
        }

        private static bool TagsDisagreeWithFileName(List<LocalWorkEvidence> files, CandidateSeries candidate)
        {
            return files.Any(f =>
            {
                var fileTitles = SeriesDistanceCalculator.ParsedTitles(f).ToList();

                return f.HasTagSeries && f.HasFileNameTitle && fileTitles.Count > 0 && !f.IsNumberless &&
                       TagTitleDistance(f, fileTitles) > CorroborationThreshold &&
                       !(TagTitleDistance(f, candidate.Titles) <= CorroborationThreshold && SeriesDistanceCalculator.TitleDistance(fileTitles, candidate.Titles) <= CorroborationThreshold);
            });
        }

        private static double TagTitleDistance(LocalWorkEvidence file, IReadOnlyCollection<string> titles)
        {
            return SeriesDistanceCalculator.TitleDistance(file.AlternativeSeriesTitles.Prepend(file.SeriesTitle), titles);
        }

        private void LogCase(LocalSeriesGroup group, List<CandidateSeries> candidates)
        {
            var series = group.Candidate == null ? "no series" : $"{group.Candidate.Series.Title} ({group.Candidate.Series.Year})";

            _logger.Debug("Identified {0} files as {1}: {2} of {3} candidates, {4}", group.Files.Count, group.Decision, series, candidates.Count, group.Reason);
        }

        private readonly record struct CandidateScore(CandidateSeries Candidate, Distance Distance);
    }
}
