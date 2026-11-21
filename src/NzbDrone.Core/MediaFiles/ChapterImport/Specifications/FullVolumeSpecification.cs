using System.Linq;
using NLog;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class FullVolumeSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public FullVolumeSpecification(Logger logger)
        {
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            if (localWork.FileChapterInfo == null)
            {
                return ImportSpecDecision.Accept();
            }

            if (localWork.FileChapterInfo.FullVolume && localWork.Works.Any(w => w.Kind == WorkKind.Volume) &&
                localWork.Works.All(w => w.Kind == WorkKind.Volume || (w.Kind == WorkKind.Chapter && localWork.FileChapterInfo.PackChapterNumbers.Any())))
            {
                _logger.Debug("File matched volume works, accepting full volume file");
                return ImportSpecDecision.Accept();
            }

            if (localWork.FileChapterInfo.IsVolumeTitle && localWork.Works.Count == 1)
            {
                _logger.Debug("File matched the work of a one-shot by title, accepting");
                return ImportSpecDecision.Accept();
            }

            if (localWork.FileChapterInfo.FullVolume)
            {
                _logger.Debug("Single chapter file detected as containing all chapters in the volume due to no chapter parsed from the file name.");
                return ImportSpecDecision.Reject(ImportRejectionReason.FullVolume, "Single chapter file contains all chapters in volumes. Review file name or manually import");
            }

            return ImportSpecDecision.Accept();
        }
    }
}
