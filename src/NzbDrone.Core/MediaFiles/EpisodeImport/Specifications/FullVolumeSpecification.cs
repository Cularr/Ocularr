using NLog;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.EpisodeImport.Specifications
{
    public class FullVolumeSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public FullVolumeSpecification(Logger logger)
        {
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalEpisode localEpisode, DownloadClientItem downloadClientItem)
        {
            if (localEpisode.FileEpisodeInfo == null)
            {
                return ImportSpecDecision.Accept();
            }

            if (localEpisode.FileEpisodeInfo.FullVolume)
            {
                _logger.Debug("Single episode file detected as containing all episodes in the volume due to no episode parsed from the file name.");
                return ImportSpecDecision.Reject(ImportRejectionReason.FullVolume, "Single episode file contains all episodes in volumes. Review file name or manually import");
            }

            return ImportSpecDecision.Accept();
        }
    }
}
