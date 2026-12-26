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
    public interface IChapterPartValidator
    {
        ChapterPartValidationResult ValidateForDownload(RemoteWork remoteWork, List<WorkFile> existingChapterPartFiles);
        ChapterPartValidationResult ValidateForImport(LocalWork localWork, List<WorkFile> existingChapterPartFiles);
        bool ArePartsCompatible(ParsedWorkInfo newPart, WorkFile existingPart);
    }

    public class ChapterPartValidationResult
    {
        public bool IsValid { get; set; }
        public string Message { get; set; }
        public ChapterPartValidationReason Reason { get; set; }

        public static ChapterPartValidationResult Accept() => new ChapterPartValidationResult { IsValid = true };

        public static ChapterPartValidationResult Reject(ChapterPartValidationReason reason, string message) => new ChapterPartValidationResult
        {
            IsValid = false,
            Reason = reason,
            Message = message
        };
    }

    public enum ChapterPartValidationReason
    {
        None,
        ReleaseGroupMismatch,
        NamingPatternMismatch,
        DuplicatePart,
        FullChapterAvailable,
        IncompleteChapterPartSet,
        UnsupportedPart,
        TotalMismatch
    }

    public class ChapterPartValidator : IChapterPartValidator
    {
        public const int MaxChapterParts = 4;

        private readonly Logger _logger;

        public ChapterPartValidator(Logger logger)
        {
            _logger = logger;
        }

        public ChapterPartValidationResult ValidateForDownload(RemoteWork remoteWork, List<WorkFile> existingChapterPartFiles)
        {
            return Validate(remoteWork.ChapterPartInfo, existingChapterPartFiles);
        }

        public ChapterPartValidationResult ValidateForImport(LocalWork localWork, List<WorkFile> existingChapterPartFiles)
        {
            return Validate(localWork.ChapterPartInfo, existingChapterPartFiles);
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
            return workFile.IsChapterPart && workFile.ChapterPart is >= 1 and <= MaxChapterParts ? workFile.ChapterPart.Value / 10m : 0m;
        }

        public static bool IsCompleteSet(IReadOnlyCollection<WorkFile> files)
        {
            if (files.Count == 0)
            {
                return false;
            }

            if (files.Any(f => !f.IsChapterPart))
            {
                return true;
            }

            return AreFromSameSource(files.Select(f => f.ReleaseGroup)) &&
                   IsCompleteChapterPartSet(files.Select(f => f.ChapterPart), files.Select(f => f.ChapterPartTotal));
        }

        public static bool AreFromSameSource(IEnumerable<string> releaseGroups)
        {
            return releaseGroups.Where(g => g.IsNotNullOrWhiteSpace()).Distinct(StringComparer.OrdinalIgnoreCase).Count() <= 1;
        }

        public static bool IsCompleteChapterPartSet(IEnumerable<int?> parts, IEnumerable<int?> totals)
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

            var total = declaredTotals.Count == 1 ? declaredTotals[0] : partNumbers.MaxOrDefault();

            return total > 0 && partNumbers.All(p => p <= total) && Enumerable.Range(1, total).All(partNumbers.Contains);
        }

        public static LocalWork FindMissingChapterPart(IEnumerable<ImportResult> importResults, Func<int, List<WorkFile>> getFilesByWork)
        {
            return importResults.Where(c => c.Result != ImportResultType.Imported)
                                .Select(c => c.ImportDecision.LocalWork)
                                .Where(l => l?.ChapterPartInfo?.ChapterPart != null && l.Works != null)
                                .FirstOrDefault(l => !l.Works.SelectMany(w => getFilesByWork(w.Id).Where(f => f.SeriesId == w.SeriesId))
                                                         .Any(f => !f.IsChapterPart || f.ChapterPart == l.ChapterPartInfo.ChapterPart));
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

        public static List<WorkFile> GetExistingFiles(List<Work> works, Func<int, List<WorkFile>> getFilesByWork)
        {
            return works.SelectMany(w => getFilesByWork(w.Id).Where(f => f.SeriesId == w.SeriesId)).ToList();
        }

        public static bool IsSupportedChapterPart(int? part, int? total)
        {
            return part is null or (>= 1 and <= MaxChapterParts) &&
                   total is null or (>= 1 and <= MaxChapterParts) &&
                   (!part.HasValue || !total.HasValue || part <= total);
        }

        public static bool IsNamedPart(SeriesWorks seriesWorks, Work partial, decimal chapterNumber, int? total)
        {
            var chapter = partial.Kind == WorkKind.PartialChapter ? seriesWorks.GetParents(partial).FirstOrDefault(w => w.Kind == WorkKind.Chapter && w.MatchesNumber(chapterNumber)) : null;

            return chapter != null && (!total.HasValue || seriesWorks.GetPartialChapters(chapter).Count == total);
        }

        private ChapterPartValidationResult Validate(ParsedWorkInfo parsedInfo, List<WorkFile> existingChapterPartFiles)
        {
            if (parsedInfo is not { IsChapterPart: true })
            {
                return ChapterPartValidationResult.Accept();
            }

            if (!IsSupportedChapterPart(parsedInfo.ChapterPart, parsedInfo.ChapterPartTotal))
            {
                _logger.Debug("Unsupported chapter part {0} of {1}", parsedInfo.ChapterPart, parsedInfo.ChapterPartTotal);
                return ChapterPartValidationResult.Reject(
                    ChapterPartValidationReason.UnsupportedPart,
                    $"Chapter part {parsedInfo.ChapterPart} of {parsedInfo.ChapterPartTotal} is not supported, at most {MaxChapterParts} parts are allowed");
            }

            // Check for existing whole-chapter files - if full chapter exists, reject chapter part
            if (existingChapterPartFiles.Exists(f => !f.IsChapterPart))
            {
                _logger.Debug("Full chapter already exists, rejecting chapter part");
                return ChapterPartValidationResult.Reject(
                    ChapterPartValidationReason.FullChapterAvailable,
                    "Full chapter file already exists, chapter parts not needed");
            }

            // Filter to only chapter part files for compatibility check
            var chapterPartFiles = existingChapterPartFiles.Where(f => f.IsChapterPart).ToList();

            var otherTotal = chapterPartFiles.FirstOrDefault(f => f.ChapterPartTotal.HasValue && parsedInfo.ChapterPartTotal.HasValue && f.ChapterPartTotal != parsedInfo.ChapterPartTotal);

            if (otherTotal != null)
            {
                return ChapterPartValidationResult.Reject(
                    ChapterPartValidationReason.TotalMismatch,
                    $"Chapter part of {parsedInfo.ChapterPartTotal} doesn't match existing parts of {otherTotal.ChapterPartTotal}");
            }

            // Validate release group compatibility
            var incompatible = chapterPartFiles.FirstOrDefault(f => !ArePartsCompatible(parsedInfo, f));

            if (incompatible != null)
            {
                return ChapterPartValidationResult.Reject(
                    ChapterPartValidationReason.ReleaseGroupMismatch,
                    $"Chapter part release group '{parsedInfo.ReleaseGroup}' doesn't match existing parts from '{incompatible.ReleaseGroup}'");
            }

            // Check for duplicate part numbers
            if (parsedInfo.ChapterPart.HasValue && chapterPartFiles.Exists(f => f.ChapterPart == parsedInfo.ChapterPart.Value))
            {
                _logger.Debug("Duplicate chapter part {0} already exists", parsedInfo.ChapterPart.Value);
                return ChapterPartValidationResult.Reject(
                    ChapterPartValidationReason.DuplicatePart,
                    $"Chapter part {parsedInfo.ChapterPart} already exists");
            }

            return ChapterPartValidationResult.Accept();
        }
    }
}
