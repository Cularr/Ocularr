using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class SplitChapterSpecification : IImportDecisionEngineSpecification
    {
        private readonly ISplitChapterValidator _splitChapterValidator;
        private readonly IMediaFileService _mediaFileService;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public SplitChapterSpecification(ISplitChapterValidator splitChapterValidator,
                                         IMediaFileService mediaFileService,
                                         IWorkService workService,
                                         Logger logger)
        {
            _splitChapterValidator = splitChapterValidator;
            _mediaFileService = mediaFileService;
            _workService = workService;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            var chapterInfo = localWork.SplitChapterInfo;

            if (chapterInfo is not { IsSplitChapter: true })
            {
                return ImportSpecDecision.Accept();
            }

            _logger.Debug("Split chapter file detected: Part {0}{1}",
                chapterInfo.SplitPart?.ToString() ?? "?",
                chapterInfo.SplitTotal.HasValue ? $"/{chapterInfo.SplitTotal}" : "");

            if (SplitChapterValidator.PartsHoldFiles(localWork.Works, _workService.GetSeriesWorks, _mediaFileService.GetFilesByWork))
            {
                _logger.Debug("Parts of the chapter are already imported, rejecting split part");
                return ImportSpecDecision.Reject(ImportRejectionReason.SplitChapterPartsExist, "Parts of this chapter are already imported, split files not needed");
            }

            var existingSplitFiles = new List<WorkFile>(localWork.Works.Count * 3);

            foreach (var chapter in localWork.Works)
            {
                var workFiles = _mediaFileService.GetFilesByWork(chapter.Id).Where(f => f.SeriesId == chapter.SeriesId);
                existingSplitFiles.AddRange(workFiles);
            }

            var validationResult = _splitChapterValidator.ValidateForImport(localWork, existingSplitFiles);

            if (!validationResult.IsValid)
            {
                _logger.Debug("Split chapter import validation failed: {0}", validationResult.Message);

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
