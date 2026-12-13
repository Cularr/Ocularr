using NLog;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class MatchingEditionSpecification : IImportDecisionEngineSpecification
    {
        private readonly IConfigService _configService;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public MatchingEditionSpecification(IConfigService configService, IWorkService workService, Logger logger)
        {
            _configService = configService;
            _workService = workService;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            if (_configService.EditionImportMode != EditionImportMode.MatchingEdition || localWork.Series == null)
            {
                return ImportSpecDecision.Accept();
            }

            var seriesWorks = localWork.SeriesWorks ?? _workService.GetSeriesWorks(localWork.Series.Id);

            if (seriesWorks.FitsMatchingEdition(localWork.Series, localWork.ToEditionInfo(), localWork.Works))
            {
                return ImportSpecDecision.Accept();
            }

            _logger.Debug("No edition matches the ISBN or language of {0}", localWork.Path);

            return ImportSpecDecision.Reject(ImportRejectionReason.NoMatchingEdition, "No matching edition for this file");
        }
    }
}
