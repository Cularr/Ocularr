using System.Collections.Generic;
using NLog;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class SplitChapterSpecification(
        ISplitChapterValidator splitChapterValidator,
        IMediaFileService mediaFileService,
        IWorkService workService,
        Logger logger) : IDownloadDecisionEngineSpecification
    {
        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteWork subject, ReleaseDecisionInformation information)
        {
            if (!subject.ParsedWorkInfo.IsSplitChapter)
            {
                return DownloadSpecDecision.Accept();
            }

            logger.Debug("Split chapter release detected: {0} (Part {1}{2})",
                subject.Release.Title,
                subject.ParsedWorkInfo.SplitPart?.ToString() ?? "?",
                subject.ParsedWorkInfo.SplitTotal.HasValue ? $"/{subject.ParsedWorkInfo.SplitTotal}" : "");

            if (SplitChapterValidator.PartsHoldFiles(subject.Works, workService.GetSeriesWorks, mediaFileService.GetFilesByWork))
            {
                logger.Debug("Parts of the chapter are already imported, rejecting split part");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.SplitChapterPartsExist, "Parts of this chapter are already imported, split files not needed");
            }

            var existingSplitFiles = new List<WorkFile>(subject.Works.Count * 3);

            foreach (var chapter in subject.Works)
            {
                var workFiles = mediaFileService.GetFilesByWork(chapter.Id);
                existingSplitFiles.AddRange(workFiles);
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
