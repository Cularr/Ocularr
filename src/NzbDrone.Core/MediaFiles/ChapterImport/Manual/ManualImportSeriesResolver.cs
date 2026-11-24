using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Manual
{
    public interface IManualImportSeriesResolver
    {
        Series FindSeries(string title);
        ManualSeriesIdentification Identify(List<string> files, params string[] names);
        List<ImportDecision> ApplyMatch(List<ImportDecision> decisions, LocalSeriesGroup match);
    }

    public class ManualImportSeriesResolver : IManualImportSeriesResolver
    {
        public const int MaxIdentifiedFiles = 100;

        private readonly IParsingService _parsingService;
        private readonly ISeriesIdentificationService _seriesIdentificationService;
        private readonly Logger _logger;

        public ManualImportSeriesResolver(IParsingService parsingService, ISeriesIdentificationService seriesIdentificationService, Logger logger)
        {
            _parsingService = parsingService;
            _seriesIdentificationService = seriesIdentificationService;
            _logger = logger;
        }

        public Series FindSeries(string title)
        {
            try
            {
                return _parsingService.GetSeries(title);
            }
            catch (MultipleSeriesFoundException e)
            {
                _logger.Warn(e, "Unable to find series from title");
                return null;
            }
        }

        public ManualSeriesIdentification Identify(List<string> files, params string[] names)
        {
            if (files.Count == 0 || files.Count > MaxIdentifiedFiles)
            {
                return new ManualSeriesIdentification(null, null);
            }

            var groups = _seriesIdentificationService.Identify(files, new IdentificationConfig { Names = names.ToList(), ForImport = true });

            return new ManualSeriesIdentification(groups.Count == 1 && groups[0].Decision != IdentificationDecision.Unknown ? groups[0] : null, groups.ToEvidence());
        }

        public List<ImportDecision> ApplyMatch(List<ImportDecision> decisions, LocalSeriesGroup match)
        {
            return match == null ? decisions : CloseSeriesMatchSpecification.Apply(decisions, match);
        }
    }
}
