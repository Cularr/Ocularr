using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;

namespace NzbDrone.Core.MediaFiles.ChapterImport
{
    public interface IImportSeriesMatchService
    {
        List<ImportDecision> Apply(List<ImportDecision> decisions, LocalSeriesGroup match);
        ImportSpecDecision Evaluate(LocalSeriesGroup match, string path);
    }

    public class ImportSeriesMatchService : IImportSeriesMatchService
    {
        public List<ImportDecision> Apply(List<ImportDecision> decisions, LocalSeriesGroup match)
        {
            return decisions.Select(decision =>
            {
                var localWork = decision.LocalWork;

                if (localWork == null)
                {
                    return decision;
                }

                localWork.SeriesMatch = match;

                return decision.WithRejection(Evaluate(match, localWork.Path));
            }).ToList();
        }

        public ImportSpecDecision Evaluate(LocalSeriesGroup match, string path)
        {
            if (match == null)
            {
                return ImportSpecDecision.Accept();
            }

            if (match.TagConflicts.TryGetValue(path, out var conflict))
            {
                return ImportSpecDecision.Reject(ImportRejectionReason.SeriesTagMismatch, conflict);
            }

            if (match.Decision == IdentificationDecision.Unknown)
            {
                return ImportSpecDecision.Accept();
            }

            if (match.Decision == IdentificationDecision.NeedsReview)
            {
                return ImportSpecDecision.Reject(match.Ambiguous ? ImportRejectionReason.SeriesAmbiguous : ImportRejectionReason.SeriesMatchNotClose, match.Reason ?? "Series match needs review");
            }

            if (SeriesMatchReasons.CoverYearConflict(match, path) is { } yearConflict)
            {
                return ImportSpecDecision.Reject(ImportRejectionReason.SeriesMatchNotClose, yearConflict);
            }

            if (match.WorkDistances.TryGetValue(path, out var distance) && distance.NormalizedDistance() > SeriesIdentificationService.WorkThreshold)
            {
                return ImportSpecDecision.Reject(ImportRejectionReason.SeriesMatchNotClose, SeriesMatchReasons.DescribeWork(match, path));
            }

            return ImportSpecDecision.Accept();
        }
    }
}
