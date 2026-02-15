using System.Collections.Generic;
using NLog;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class SplitChapterSpecification(
        ISplitChapterValidator splitChapterValidator,
        IMediaFileService mediaFileService,
        Logger logger) : IDownloadDecisionEngineSpecification
    {
        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteChapter subject, ReleaseDecisionInformation information)
        {
            if (!subject.ParsedChapterInfo.IsSplitChapter)
            {
                return DownloadSpecDecision.Accept();
            }

            logger.Debug("Split chapter release detected: {0} (Part {1}{2})",
                subject.Release.Title,
                subject.ParsedChapterInfo.SplitPart?.ToString() ?? "?",
                subject.ParsedChapterInfo.SplitTotal.HasValue ? $"/{subject.ParsedChapterInfo.SplitTotal}" : "");

            var existingSplitFiles = new List<ChapterFile>(subject.Chapters.Count * 3);
            foreach (var chapter in subject.Chapters)
            {
                var chapterFiles = mediaFileService.GetSplitFilesForChapter(chapter.Id);
                existingSplitFiles.AddRange(chapterFiles);
            }

            var validationResult = splitChapterValidator.ValidateForDownload(subject, existingSplitFiles);

            if (!validationResult.IsValid)
            {
                logger.Debug("Split chapter validation failed: {0}", validationResult.Message);
                return DownloadSpecDecision.Reject(DownloadRejectionReason.SplitChapterIncompatible, validationResult.Message);
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
