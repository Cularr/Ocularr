using System.Collections.Generic;
using NLog;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class SplitChapterSpecification(
        ISplitChapterValidator splitChapterValidator,
        IMediaFileService mediaFileService,
        Logger logger) : IImportDecisionEngineSpecification
    {
        public ImportSpecDecision IsSatisfiedBy(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            var chapterInfo = localChapter.FileChapterInfo ?? localChapter.FolderChapterInfo ?? localChapter.DownloadClientChapterInfo;

            if (chapterInfo is not { IsSplitChapter: true })
            {
                return ImportSpecDecision.Accept();
            }

            logger.Debug("Split chapter file detected: Part {0}{1}",
                chapterInfo.SplitPart?.ToString() ?? "?",
                chapterInfo.SplitTotal.HasValue ? $"/{chapterInfo.SplitTotal}" : "");

            var existingSplitFiles = new List<ChapterFile>(localChapter.Chapters.Count * 3);
            foreach (var chapter in localChapter.Chapters)
            {
                var chapterFiles = mediaFileService.GetSplitFilesForChapter(chapter.Id);
                existingSplitFiles.AddRange(chapterFiles);
            }

            var validationResult = splitChapterValidator.ValidateForImport(localChapter, existingSplitFiles);

            if (!validationResult.IsValid)
            {
                logger.Debug("Split chapter import validation failed: {0}", validationResult.Message);

                var reason = validationResult.Reason switch
                {
                    SplitChapterValidationReason.ReleaseGroupMismatch => ImportRejectionReason.SplitChapterReleaseGroupMismatch,
                    SplitChapterValidationReason.DuplicatePart => ImportRejectionReason.SplitChapterDuplicate,
                    SplitChapterValidationReason.FullChapterAvailable => ImportRejectionReason.SplitChapterFullExists,
                    _ => ImportRejectionReason.SplitChapterIncompatible
                };

                return ImportSpecDecision.Reject(reason, validationResult.Message);
            }

            return ImportSpecDecision.Accept();
        }
    }
}
