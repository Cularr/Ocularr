using NLog;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class CloseSeriesMatchSpecification : IImportDecisionEngineSpecification
    {
        private readonly IImportSeriesMatchService _importSeriesMatchService;
        private readonly Logger _logger;

        public CloseSeriesMatchSpecification(IImportSeriesMatchService importSeriesMatchService, Logger logger)
        {
            _importSeriesMatchService = importSeriesMatchService;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            var result = _importSeriesMatchService.Evaluate(localWork.SeriesMatch, localWork.Path);

            if (!result.Accepted)
            {
                _logger.Debug("Series match for {0} is not close: {1}", localWork.Path, result.Message);
            }

            return result;
        }
    }
}
