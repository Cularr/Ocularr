using NLog;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class GrabbedSeriesTagsSpecification : IImportDecisionEngineSpecification
    {
        private readonly IDownloadSeriesResolver _downloadSeriesResolver;
        private readonly ISeriesIdentificationService _seriesIdentificationService;
        private readonly IEvidenceReader _evidenceReader;
        private readonly Logger _logger;

        public GrabbedSeriesTagsSpecification(IDownloadSeriesResolver downloadSeriesResolver, ISeriesIdentificationService seriesIdentificationService, IEvidenceReader evidenceReader, Logger logger)
        {
            _downloadSeriesResolver = downloadSeriesResolver;
            _seriesIdentificationService = seriesIdentificationService;
            _evidenceReader = evidenceReader;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            if (!_downloadSeriesResolver.IsGrabbed(downloadClientItem))
            {
                return ImportSpecDecision.Accept();
            }

            var conflict = _seriesIdentificationService.FindTagConflict(localWork.Evidence ?? _evidenceReader.Read(localWork.Path), localWork.Series);

            if (conflict != null)
            {
                _logger.Debug("{0}: {1}", localWork.Path, conflict);
                return ImportSpecDecision.Reject(ImportRejectionReason.SeriesTagMismatch, conflict);
            }

            return ImportSpecDecision.Accept();
        }
    }
}
