using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class ChapterPartSpecification : IDownloadDecisionEngineSpecification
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

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteWork subject, ReleaseDecisionInformation information)
        {
            if (subject.ChapterPartInfo?.IsChapterPart != true)
            {
                return DownloadSpecDecision.Accept();
            }

            _logger.Debug("Chapter part release detected: {0} (Part {1}{2})",
                subject.Release.Title,
                subject.ChapterPartInfo.ChapterPart?.ToString() ?? "?",
                subject.ChapterPartInfo.ChapterPartTotal.HasValue ? $"/{subject.ChapterPartInfo.ChapterPartTotal}" : "");

            if (ChapterPartValidator.PartsHoldFiles(subject.Works, _workService.GetSeriesWorks, _mediaFileService.GetFilesByWork))
            {
                _logger.Debug("Partial chapters of the chapter are already imported, rejecting chapter part");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.ChapterPartPartsExist, "Partial chapters of this chapter are already imported, chapter parts not needed");
            }

            var existingChapterPartFiles = new List<WorkFile>(subject.Works.Count * 3);

            foreach (var chapter in subject.Works)
            {
                var workFiles = _mediaFileService.GetFilesByWork(chapter.Id).Where(f => f.SeriesId == chapter.SeriesId);
                existingChapterPartFiles.AddRange(workFiles);
            }

            var validationResult = _chapterPartValidator.ValidateForDownload(subject, existingChapterPartFiles);

            if (!validationResult.IsValid)
            {
                _logger.Debug("Chapter part validation failed: {0}", validationResult.Message);
                return DownloadSpecDecision.Reject(DownloadRejectionReason.ChapterPartIncompatible, validationResult.Message);
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
