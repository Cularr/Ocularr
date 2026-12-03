using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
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
        private readonly IImportSeriesMatchService _importSeriesMatchService;

        public ManualImportSeriesResolver(IParsingService parsingService, ISeriesIdentificationService seriesIdentificationService, IImportSeriesMatchService importSeriesMatchService)
        {
            _parsingService = parsingService;
            _seriesIdentificationService = seriesIdentificationService;
            _importSeriesMatchService = importSeriesMatchService;
        }

        public Series FindSeries(string title)
        {
            return _parsingService.GetSeries(title);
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
            return match == null ? decisions : _importSeriesMatchService.Apply(decisions, match);
        }
    }
}
