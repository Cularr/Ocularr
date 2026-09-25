using NLog;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class FullVolumeSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public FullVolumeSpecification(Logger logger)
        {
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            if (localChapter.FileChapterInfo == null)
            {
                return ImportSpecDecision.Accept();
            }

            if (localChapter.FileChapterInfo.FullVolume)
            {
                _logger.Debug("Single chapter file detected as containing all chapters in the volume due to no chapter parsed from the file name.");
                return ImportSpecDecision.Reject(ImportRejectionReason.FullVolume, "Single chapter file contains all chapters in volumes. Review file name or manually import");
            }

            return ImportSpecDecision.Accept();
        }
    }
}
