using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class ChapterPartSpecification : IImportDecisionEngineSpecification
    {
        private readonly IChapterPartValidator _chapterPartValidator;
        private readonly IMediaFileService _mediaFileService;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public ChapterPartSpecification(IChapterPartValidator chapterPartValidator,
                                         IMediaFileService mediaFileService,
                                         IWorkService workService,
                                         Logger logger)
        {
            _chapterPartValidator = chapterPartValidator;
            _mediaFileService = mediaFileService;
            _workService = workService;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            var chapterInfo = localWork.ChapterPartInfo;

            if (chapterInfo is not { IsChapterPart: true })
            {
                return ImportSpecDecision.Accept();
            }

            _logger.Debug("Chapter part file detected: Part {0}{1}",
                chapterInfo.ChapterPart?.ToString() ?? "?",
                chapterInfo.ChapterPartTotal.HasValue ? $"/{chapterInfo.ChapterPartTotal}" : "");

            if (ChapterPartValidator.PartsHoldFiles(localWork.Works, _workService.GetSeriesWorks, _mediaFileService.GetFilesByWork))
            {
                _logger.Debug("Partial chapters of the chapter are already imported, rejecting chapter part");
                return ImportSpecDecision.Reject(ImportRejectionReason.ChapterPartPartsExist, "Partial chapters of this chapter are already imported, chapter parts not needed");
            }

            var existingChapterPartFiles = new List<WorkFile>(localWork.Works.Count * 3);

            foreach (var chapter in localWork.Works)
            {
                var workFiles = _mediaFileService.GetFilesByWork(chapter.Id).Where(f => f.SeriesId == chapter.SeriesId);
                existingChapterPartFiles.AddRange(workFiles);
            }

            var validationResult = _chapterPartValidator.ValidateForImport(localWork, existingChapterPartFiles);

            if (!validationResult.IsValid)
            {
                _logger.Debug("Chapter part import validation failed: {0}", validationResult.Message);

                var reason = validationResult.Reason switch
                {
                    ChapterPartValidationReason.ReleaseGroupMismatch => ImportRejectionReason.ChapterPartReleaseGroupMismatch,
                    ChapterPartValidationReason.DuplicatePart => ImportRejectionReason.ChapterPartDuplicate,
                    ChapterPartValidationReason.FullChapterAvailable => ImportRejectionReason.ChapterPartFullExists,
                    _ => ImportRejectionReason.ChapterPartIncompatible
                };

                return ImportSpecDecision.Reject(reason, validationResult.Message);
            }

            return ImportSpecDecision.Accept();
        }
    }
}
