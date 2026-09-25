using NLog;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class SameChaptersImportSpecification : IImportDecisionEngineSpecification
    {
        private readonly SameChaptersSpecification _sameChaptersSpecification;
        private readonly Logger _logger;

        public SameChaptersImportSpecification(SameChaptersSpecification sameChaptersSpecification, Logger logger)
        {
            _sameChaptersSpecification = sameChaptersSpecification;
            _logger = logger;
        }

        public RejectionType Type => RejectionType.Permanent;

        public ImportSpecDecision IsSatisfiedBy(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            if (_sameChaptersSpecification.IsSatisfiedBy(localChapter.Chapters))
            {
                return ImportSpecDecision.Accept();
            }

            _logger.Debug("Chapter file on disk contains more chapters than this file contains");
            return ImportSpecDecision.Reject(ImportRejectionReason.ExistingFileHasMoreChapters, "Chapter file on disk contains more chapters than this file contains");
        }
    }
}
