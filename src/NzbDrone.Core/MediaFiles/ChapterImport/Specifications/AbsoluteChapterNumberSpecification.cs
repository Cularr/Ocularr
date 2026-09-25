using System;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class AbsoluteChapterNumberSpecification : IImportDecisionEngineSpecification
    {
        private readonly IBuildFileNames _buildFileNames;
        private readonly Logger _logger;

        public AbsoluteChapterNumberSpecification(IBuildFileNames buildFileNames, Logger logger)
        {
            _buildFileNames = buildFileNames;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            if (localChapter.Series.Ordering != Order.Sequential)
            {
                _logger.Debug("Series type is not sequential, skipping check");
                return ImportSpecDecision.Accept();
            }

            if (!_buildFileNames.RequiresAbsoluteChapterNumber())
            {
                _logger.Debug("File name format does not require absolute chapter number, skipping check");
                return ImportSpecDecision.Accept();
            }

            foreach (var chapter in localChapter.Chapters)
            {
                var releaseDateUtc = chapter.ReleaseDateUtc;
                var absoluteChapterNumber = chapter.AbsoluteChapterNumber;

                if (releaseDateUtc.HasValue && releaseDateUtc.Value.Before(DateTime.UtcNow.AddDays(-1)))
                {
                    _logger.Debug("Chapter released more than 1 day ago");
                    continue;
                }

                if (!absoluteChapterNumber.HasValue)
                {
                    _logger.Debug("Chapter does not have an absolute chapter number and recently released");

                    return ImportSpecDecision.Reject(ImportRejectionReason.MissingAbsoluteChapterNumber, "Chapter does not have an absolute chapter number and recently released");
                }
            }

            return ImportSpecDecision.Accept();
        }
    }
}
