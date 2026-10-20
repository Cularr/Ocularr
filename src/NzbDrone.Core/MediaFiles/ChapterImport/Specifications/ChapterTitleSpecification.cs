using System;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class ChapterTitleSpecification : IImportDecisionEngineSpecification
    {
        private readonly IConfigService _configService;
        private readonly IBuildFileNames _buildFileNames;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public ChapterTitleSpecification(IConfigService configService,
                                         IBuildFileNames buildFileNames,
                                         IWorkService workService,
                                         Logger logger)
        {
            _configService = configService;
            _buildFileNames = buildFileNames;
            _workService = workService;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            if (localWork.ExistingFile)
            {
                _logger.Debug("{0} is in series folder, skipping check", localWork.Path);
                return ImportSpecDecision.Accept();
            }

            var chapterTitleRequired = _configService.ChapterTitleRequired;

            if (chapterTitleRequired == ChapterTitleRequiredType.Never)
            {
                _logger.Debug("Chapter titles are never required, skipping check");
                return ImportSpecDecision.Accept();
            }

            if (!_buildFileNames.RequiresChapterTitle(localWork.Series, localWork.Works))
            {
                _logger.Debug("File name format does not require chapter title, skipping check");
                return ImportSpecDecision.Accept();
            }

            var chapters = localWork.Works;
            var firstChapter = chapters.First();
            var chaptersInVolume = firstChapter.VolumeNumber.HasValue ? _workService.GetWorksByVolume(firstChapter.SeriesId, firstChapter.VolumeNumber.Value) : chapters;
            var allChaptersOnTheSameDay = firstChapter.HasExactReleaseDate && chapters.All(e =>
                                              !e.ReleaseDateUtc.HasValue ||
                                              (e.HasExactReleaseDate && e.ReleaseDateUtc.Value == firstChapter.ReleaseDateUtc.Value));

            if (chapterTitleRequired == ChapterTitleRequiredType.BulkVolumeReleases &&
                allChaptersOnTheSameDay &&
                chaptersInVolume.Count(e => !e.ReleaseDateUtc.HasValue ||
                                            (e.HasExactReleaseDate && e.ReleaseDateUtc.Value == firstChapter.ReleaseDateUtc.Value)) < 4)
            {
                _logger.Debug("Chapter title only required for bulk volume releases");
                return ImportSpecDecision.Accept();
            }

            foreach (var chapter in chapters)
            {
                var releaseDateUtc = chapter.ReleaseDateUtc;
                var title = chapter.Title;

                if (releaseDateUtc.HasValue && releaseDateUtc.Value.Before(DateTime.UtcNow.AddHours(-48)))
                {
                    _logger.Debug("Chapter released more than 48 hours ago");
                    continue;
                }

                if (title.IsNullOrWhiteSpace())
                {
                    _logger.Debug("Chapter does not have a title and recently released");

                    return ImportSpecDecision.Reject(ImportRejectionReason.TitleMissing, "Chapter does not have a title and recently released");
                }

                if (title.Equals("TBA"))
                {
                    _logger.Debug("Chapter has a TBA title and recently released");

                    return ImportSpecDecision.Reject(ImportRejectionReason.TitleTba, "Chapter has a TBA title and recently released");
                }
            }

            return ImportSpecDecision.Accept();
        }
    }
}
