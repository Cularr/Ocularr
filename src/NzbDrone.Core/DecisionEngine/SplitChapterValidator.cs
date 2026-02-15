using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine
{
    public interface ISplitChapterValidator
    {
        SplitChapterValidationResult ValidateForDownload(RemoteChapter remoteChapter, List<ChapterFile> existingSplitFiles);
        SplitChapterValidationResult ValidateForImport(LocalChapter localChapter, List<ChapterFile> existingSplitFiles);
        bool ArePartsCompatible(ParsedChapterInfo newPart, ChapterFile existingPart);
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
        IncompleteSplitSet
    }

    public class SplitChapterValidator(Logger logger) : ISplitChapterValidator
    {
        public SplitChapterValidationResult ValidateForDownload(RemoteChapter remoteChapter, List<ChapterFile> existingSplitFiles)
        {
            var parsedInfo = remoteChapter.ParsedChapterInfo;

            if (!parsedInfo.IsSplitChapter)
            {
                return SplitChapterValidationResult.Accept();
            }

            // Check for existing non-split files - if full chapter exists, reject split
            var hasFullChapter = existingSplitFiles.Exists(f => !f.IsSplitPart);
            if (hasFullChapter)
            {
                logger.Debug("Full chapter already exists, rejecting split part download");
                return SplitChapterValidationResult.Reject(
                    SplitChapterValidationReason.FullChapterAvailable,
                    "Full chapter file already exists, split parts not needed");
            }

            // Filter to only split files for compatibility check
            var splitFiles = existingSplitFiles.Where(f => f.IsSplitPart).ToList();

            if (splitFiles.Count == 0)
            {
                return SplitChapterValidationResult.Accept();
            }

            // Validate release group compatibility
            var existingReleaseGroup = splitFiles
                .Select(f => f.ReleaseGroup)
                .FirstOrDefault(rg => rg.IsNotNullOrWhiteSpace());

            var newReleaseGroup = parsedInfo.ReleaseGroup;

            if (existingReleaseGroup.IsNotNullOrWhiteSpace() &&
                newReleaseGroup.IsNotNullOrWhiteSpace() &&
                !string.Equals(existingReleaseGroup, newReleaseGroup, StringComparison.OrdinalIgnoreCase))
            {
                logger.Debug("Release group mismatch: existing {0}, new {1}", existingReleaseGroup, newReleaseGroup);
                return SplitChapterValidationResult.Reject(
                    SplitChapterValidationReason.ReleaseGroupMismatch,
                    $"Split part release group '{newReleaseGroup}' doesn't match existing parts from '{existingReleaseGroup}'");
            }

            // Check for duplicate part numbers
            if (parsedInfo.SplitPart.HasValue)
            {
                var hasDuplicate = splitFiles.Exists(f => f.SplitPart == parsedInfo.SplitPart.Value);
                if (hasDuplicate)
                {
                    logger.Debug("Duplicate split part {0} already exists", parsedInfo.SplitPart.Value);
                    return SplitChapterValidationResult.Reject(
                        SplitChapterValidationReason.DuplicatePart,
                        $"Split part {parsedInfo.SplitPart} already exists");
                }
            }

            return SplitChapterValidationResult.Accept();
        }

        public SplitChapterValidationResult ValidateForImport(LocalChapter localChapter, List<ChapterFile> existingSplitFiles)
        {
            var parsedInfo = localChapter.FileChapterInfo ?? localChapter.FolderChapterInfo ?? localChapter.DownloadClientChapterInfo;

            if (parsedInfo is not { IsSplitChapter: true })
            {
                return SplitChapterValidationResult.Accept();
            }

            // Check for existing non-split files
            var hasFullChapter = existingSplitFiles.Exists(f => !f.IsSplitPart);
            if (hasFullChapter)
            {
                logger.Debug("Full chapter file exists, skipping split part import");
                return SplitChapterValidationResult.Reject(
                    SplitChapterValidationReason.FullChapterAvailable,
                    "Full chapter file already exists");
            }

            // Filter to only split files
            var splitFiles = existingSplitFiles.Where(f => f.IsSplitPart).ToList();

            if (splitFiles.Count == 0)
            {
                return SplitChapterValidationResult.Accept();
            }

            // Validate release group compatibility
            foreach (var existingFile in splitFiles)
            {
                if (!ArePartsCompatible(parsedInfo, existingFile))
                {
                    return SplitChapterValidationResult.Reject(
                        SplitChapterValidationReason.ReleaseGroupMismatch,
                        $"Split part doesn't match existing parts (release group: {existingFile.ReleaseGroup})");
                }
            }

            // Check for duplicate part numbers
            if (parsedInfo.SplitPart.HasValue)
            {
                var hasDuplicate = splitFiles.Exists(f => f.SplitPart == parsedInfo.SplitPart.Value);
                if (hasDuplicate)
                {
                    logger.Debug("Duplicate split part {0} already exists", parsedInfo.SplitPart.Value);
                    return SplitChapterValidationResult.Reject(
                        SplitChapterValidationReason.DuplicatePart,
                        $"Split part {parsedInfo.SplitPart} already exists");
                }
            }

            return SplitChapterValidationResult.Accept();
        }

        public bool ArePartsCompatible(ParsedChapterInfo newPart, ChapterFile existingPart)
        {
            if (newPart.ReleaseGroup.IsNullOrWhiteSpace() || existingPart.ReleaseGroup.IsNullOrWhiteSpace())
            {
                return true;
            }

            if (!string.Equals(newPart.ReleaseGroup, existingPart.ReleaseGroup, StringComparison.OrdinalIgnoreCase))
            {
                logger.Debug("Release group mismatch: new '{0}' vs existing '{1}'", newPart.ReleaseGroup, existingPart.ReleaseGroup);
                return false;
            }

            return true;
        }
    }
}
