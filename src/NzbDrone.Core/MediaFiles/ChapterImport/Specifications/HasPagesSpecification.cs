using NLog;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    // TODO: Adding HasDRMSpecification to detect DRM-protected EPUB/PDF files.
    // Currently, if ComicFileInfoReader can't read a DRM file, it returns null and this spec accepts it.
    // A proper DRM check would require: EPUB - check META-INF/encryption.xml; PDF - try decrypt with empty password.
    public class HasPagesSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public HasPagesSpecification(Logger logger)
        {
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            if (localWork.MediaInfo == null)
            {
                _logger.Debug("No media info available, skipping page check");
                return ImportSpecDecision.Accept();
            }

            if (localWork.MediaInfo.IsEncrypted)
            {
                _logger.Debug("File is password protected");
                return ImportSpecDecision.Reject(ImportRejectionReason.PasswordProtected, "File is password protected");
            }

            if (localWork.MediaInfo.PageCount > 0)
            {
                return ImportSpecDecision.Accept();
            }

            _logger.Debug("Archive appears to have 0 pages");
            return ImportSpecDecision.Reject(ImportRejectionReason.NoPages, "Archive appears to have 0 pages");
        }
    }
}
