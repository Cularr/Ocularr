using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.DecisionEngine
{
    public interface ISplitChapterValidator
    {
        SplitChapterValidationResult ValidateForDownload(RemoteWork remoteWork, List<WorkFile> existingSplitFiles);
        SplitChapterValidationResult ValidateForImport(LocalWork localWork, List<WorkFile> existingSplitFiles);
        bool ArePartsCompatible(ParsedWorkInfo newPart, WorkFile existingPart);
    }

    public class SplitChapterValidationResult
    {
        public bool IsValid { get; set; }
        public string Message { get; set; }
        public SplitChapterValidationReason Reason { get; set; }

        public static SplitChapterValidationResult Accept() => new SplitChapterValidationResult { IsValid = true };

        public static SplitChapterValidationResult Reject(SplitChapterValidationReason reason, string message) => new SplitChapterValidationResult
        {
            IsValid = false,
            Reason = reason,
            Message = message
        };
    }

    public enum SplitChapterValidationReason
    {
        None,
        ReleaseGroupMismatch,
        NamingPatternMismatch,
        DuplicatePart,
        FullChapterAvailable,
        IncompleteSplitSet,
        UnsupportedPart,
        TotalMismatch
    }

    public class SplitChapterValidator : ISplitChapterValidator
    {
        public const int MaxSplitParts = 4;

        private readonly Logger _logger;

        public SplitChapterValidator(Logger logger)
        {
            _logger = logger;
        }

        public SplitChapterValidationResult ValidateForDownload(RemoteWork remoteWork, List<WorkFile> existingSplitFiles)
        {
            return Validate(remoteWork.ParsedWorkInfo, existingSplitFiles);
        }

        public SplitChapterValidationResult ValidateForImport(LocalWork localWork, List<WorkFile> existingSplitFiles)
        {
            return Validate(localWork.SplitChapterInfo, existingSplitFiles);
        }

        public bool ArePartsCompatible(ParsedWorkInfo newPart, WorkFile existingPart)
        {
            if (newPart.ReleaseGroup.IsNullOrWhiteSpace() || existingPart.ReleaseGroup.IsNullOrWhiteSpace())
            {
                return true;
            }

            if (!string.Equals(newPart.ReleaseGroup, existingPart.ReleaseGroup, StringComparison.OrdinalIgnoreCase))
            {
                _logger.Debug("Release group mismatch: new '{0}' vs existing '{1}'", newPart.ReleaseGroup, existingPart.ReleaseGroup);
                return false;
            }

            return true;
        }

        public static decimal GetNumberOffset(WorkFile workFile)
        {
            return workFile.IsSplitPart && workFile.SplitPart is >= 1 and <= MaxSplitParts ? workFile.SplitPart.Value / 10m : 0m;
        }

        public static bool IsCompleteSet(IReadOnlyCollection<WorkFile> files)
        {
            if (files.Count == 0)
            {
                return false;
            }

            if (files.Any(f => !f.IsSplitPart))
            {
                return true;
            }

            return AreFromSameSource(files.Select(f => f.ReleaseGroup)) &&
                   IsCompleteSplit(files.Select(f => f.SplitPart), files.Select(f => f.SplitTotal));
        }

        public static bool AreFromSameSource(IEnumerable<string> releaseGroups)
        {
            return releaseGroups.Where(g => g.IsNotNullOrWhiteSpace()).Distinct(StringComparer.OrdinalIgnoreCase).Count() <= 1;
        }

        public static bool IsCompleteSplit(IEnumerable<int?> parts, IEnumerable<int?> totals)
        {
            var declaredTotals = totals.Where(t => t.HasValue).Select(t => t.Value).Distinct().ToList();

            if (declaredTotals.Count > 1)
            {
                return false;
            }

            var partNumbers = parts.Where(p => p.HasValue).Select(p => p.Value).ToHashSet();

            if (declaredTotals.Count == 0 && partNumbers.Count < 2)
            {
                return false;
            }

            var total = declaredTotals.Count == 1 ? declaredTotals[0] : partNumbers.DefaultIfEmpty(0).Max();

            return total > 0 && partNumbers.All(p => p <= total) && Enumerable.Range(1, total).All(partNumbers.Contains);
        }

        public static LocalWork FindMissingSplitPart(IEnumerable<ImportResult> importResults, Func<int, List<WorkFile>> getFilesByWork)
        {
            return importResults.Where(c => c.Result != ImportResultType.Imported)
                                .Select(c => c.ImportDecision.LocalWork)
                                .Where(l => l?.SplitChapterInfo?.SplitPart != null && l.Works != null)
                                .FirstOrDefault(l => !l.Works.SelectMany(w => getFilesByWork(w.Id).Where(f => f.SeriesId == w.SeriesId))
                                                         .Any(f => !f.IsSplitPart || f.SplitPart == l.SplitChapterInfo.SplitPart));
        }

        public static bool PartsHoldFiles(List<Work> works, Func<int, SeriesWorks> getSeriesWorks, Func<int, List<WorkFile>> getFilesByWork)
        {
            if (!works.Any(w => w.Kind == WorkKind.Chapter))
            {
                return false;
            }

            var seriesId = works.First().SeriesId;
            var partIds = getSeriesWorks(seriesId).GetCoveredIds(works);
            partIds.ExceptWith(works.Select(w => w.Id));

            return partIds.Any(id => getFilesByWork(id).Any(f => f.SeriesId == seriesId));
        }

        public static bool IsSupportedSplit(int? part, int? total)
        {
            return part is null or (>= 1 and <= MaxSplitParts) &&
                   total is null or (>= 1 and <= MaxSplitParts) &&
                   (!part.HasValue || !total.HasValue || part <= total);
        }

        private SplitChapterValidationResult Validate(ParsedWorkInfo parsedInfo, List<WorkFile> existingSplitFiles)
        {
            if (parsedInfo is not { IsSplitChapter: true })
            {
                return SplitChapterValidationResult.Accept();
            }

            if (!IsSupportedSplit(parsedInfo.SplitPart, parsedInfo.SplitTotal))
            {
                _logger.Debug("Unsupported split part {0} of {1}", parsedInfo.SplitPart, parsedInfo.SplitTotal);
                return SplitChapterValidationResult.Reject(
                    SplitChapterValidationReason.UnsupportedPart,
                    $"Split part {parsedInfo.SplitPart} of {parsedInfo.SplitTotal} is not supported, at most {MaxSplitParts} parts are allowed");
            }

            // Check for existing non-split files - if full chapter exists, reject split
            if (existingSplitFiles.Exists(f => !f.IsSplitPart))
            {
                _logger.Debug("Full chapter already exists, rejecting split part");
                return SplitChapterValidationResult.Reject(
                    SplitChapterValidationReason.FullChapterAvailable,
                    "Full chapter file already exists, split parts not needed");
            }

            // Filter to only split files for compatibility check
            var splitFiles = existingSplitFiles.Where(f => f.IsSplitPart).ToList();

            var otherTotal = splitFiles.FirstOrDefault(f => f.SplitTotal.HasValue && parsedInfo.SplitTotal.HasValue && f.SplitTotal != parsedInfo.SplitTotal);

            if (otherTotal != null)
            {
                return SplitChapterValidationResult.Reject(
                    SplitChapterValidationReason.TotalMismatch,
                    $"Split part of {parsedInfo.SplitTotal} doesn't match existing parts of {otherTotal.SplitTotal}");
            }

            // Validate release group compatibility
            var incompatible = splitFiles.FirstOrDefault(f => !ArePartsCompatible(parsedInfo, f));

            if (incompatible != null)
            {
                return SplitChapterValidationResult.Reject(
                    SplitChapterValidationReason.ReleaseGroupMismatch,
                    $"Split part release group '{parsedInfo.ReleaseGroup}' doesn't match existing parts from '{incompatible.ReleaseGroup}'");
            }

            // Check for duplicate part numbers
            if (parsedInfo.SplitPart.HasValue && splitFiles.Exists(f => f.SplitPart == parsedInfo.SplitPart.Value))
            {
                _logger.Debug("Duplicate split part {0} already exists", parsedInfo.SplitPart.Value);
                return SplitChapterValidationResult.Reject(
                    SplitChapterValidationReason.DuplicatePart,
                    $"Split part {parsedInfo.SplitPart} already exists");
            }

            return SplitChapterValidationResult.Accept();
        }
    }
}
