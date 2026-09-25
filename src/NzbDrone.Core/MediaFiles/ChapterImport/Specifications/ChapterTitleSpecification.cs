using System;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class ChapterTitleSpecification : IImportDecisionEngineSpecification
    {
        private readonly IConfigService _configService;
        private readonly IBuildFileNames _buildFileNames;
        private readonly IChapterService _chapterService;
        private readonly Logger _logger;

        public ChapterTitleSpecification(IConfigService configService,
                                         IBuildFileNames buildFileNames,
                                         IChapterService chapterService,
                                         Logger logger)
        {
            _configService = configService;
            _buildFileNames = buildFileNames;
            _chapterService = chapterService;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            if (localChapter.ExistingFile)
            {
                _logger.Debug("{0} is in series folder, skipping check", localChapter.Path);
                return ImportSpecDecision.Accept();
            }

            var chapterTitleRequired = _configService.ChapterTitleRequired;

            if (chapterTitleRequired == ChapterTitleRequiredType.Never)
            {
                _logger.Debug("Chapter titles are never required, skipping check");
                return ImportSpecDecision.Accept();
            }

            if (!_buildFileNames.RequiresChapterTitle(localChapter.Series, localChapter.Chapters))
            {
                _logger.Debug("File name format does not require chapter title, skipping check");
                return ImportSpecDecision.Accept();
            }

            var chapters = localChapter.Chapters;
            var firstChapter = chapters.First();
            var chaptersInVolume = _chapterService.GetChaptersByVolume(firstChapter.SeriesId, firstChapter.ChapterNumber);
            var allChaptersOnTheSameDay = firstChapter.ReleaseDateUtc.HasValue && chapters.All(e =>
                                              !e.ReleaseDateUtc.HasValue ||
                                              e.ReleaseDateUtc.Value == firstChapter.ReleaseDateUtc.Value);

            if (chapterTitleRequired == ChapterTitleRequiredType.BulkVolumeReleases &&
                allChaptersOnTheSameDay &&
                chaptersInVolume.Count(e => !e.ReleaseDateUtc.HasValue ||
                                            e.ReleaseDateUtc.Value == firstChapter.ReleaseDateUtc.Value) < 4)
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
