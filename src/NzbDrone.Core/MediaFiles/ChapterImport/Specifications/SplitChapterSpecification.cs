using NLog;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class SplitChapterSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public SplitChapterSpecification(Logger logger)
        {
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            if (localChapter.FileChapterInfo == null)
            {
                return ImportSpecDecision.Accept();
            }

            if (localChapter.FileChapterInfo.IsSplitChapter)
            {
                _logger.Debug("Single chapter split into multiple files");
                return ImportSpecDecision.Reject(ImportRejectionReason.SplitChapter, "Single chapter split into multiple files");
            }

            return ImportSpecDecision.Accept();
        }
    }
}
