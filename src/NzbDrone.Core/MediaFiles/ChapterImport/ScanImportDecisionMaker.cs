using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport
{
    public interface IScanImportDecisionMaker
    {
        List<ImportDecision> GetImportDecisions(List<string> mediaFiles, Series series);
    }

    public class ScanImportDecisionMaker : IScanImportDecisionMaker
    {
        private readonly IMakeImportDecision _importDecisionMaker;
        private readonly IEditionSelectionService _editionSelectionService;
        private readonly IUnsortedFileResolver _unsortedFileResolver;
        private readonly IRootFolderService _rootFolderService;
        private readonly IWorkService _workService;
        private readonly IWorkFileWorkRepository _workFileWorkRepository;
        private readonly IConfigService _configService;
        private readonly ILocalWorkCustomFormatCalculationService _formatCalculator;

        public ScanImportDecisionMaker(IMakeImportDecision importDecisionMaker,
                                       IEditionSelectionService editionSelectionService,
                                       IUnsortedFileResolver unsortedFileResolver,
                                       IRootFolderService rootFolderService,
                                       IWorkService workService,
                                       IWorkFileWorkRepository workFileWorkRepository,
                                       IConfigService configService,
                                       ILocalWorkCustomFormatCalculationService formatCalculator)
        {
            _importDecisionMaker = importDecisionMaker;
            _editionSelectionService = editionSelectionService;
            _unsortedFileResolver = unsortedFileResolver;
            _rootFolderService = rootFolderService;
            _workService = workService;
            _workFileWorkRepository = workFileWorkRepository;
            _configService = configService;
            _formatCalculator = formatCalculator;
        }

        public List<ImportDecision> GetImportDecisions(List<string> mediaFiles, Series series)
        {
            return ClaimVolumes(SelectEdition(mediaFiles, series), series);
        }

        private List<ImportDecision> SelectEdition(List<string> mediaFiles, Series series)
        {
            var decisions = GetScanDecisions(mediaFiles, series);

            if (series.AddOptions == null || _configService.EditionImportMode == EditionImportMode.MatchingEdition)
            {
                return decisions;
            }

            var unsorted = series.AddOptions.UnsortedFiles?.Count > 0
                ? _unsortedFileResolver.GetImportDecisions(series, _rootFolderService.GetBestRootFolderPath(series.Path), series.AddOptions.UnsortedFiles)
                : new List<ImportDecision>();

            if (_editionSelectionService.SelectFromDisk(series, decisions.Concat(unsorted).Select(d => d.LocalWork).ToList()))
            {
                decisions = GetScanDecisions(mediaFiles, series);
            }

            return decisions;
        }

        private List<ImportDecision> GetScanDecisions(List<string> mediaFiles, Series series)
        {
            return mediaFiles.Any() ? _importDecisionMaker.GetImportDecisions(mediaFiles, series, false) : new List<ImportDecision>();
        }

        private List<ImportDecision> ClaimVolumes(List<ImportDecision> decisions, Series series)
        {
            var claiming = decisions.Where(d => d.Rejections.All(r => r.Reason is ImportRejectionReason.NotQualityUpgrade or ImportRejectionReason.NotRevisionUpgrade or ImportRejectionReason.NotCustomFormatUpgrade or ImportRejectionReason.NotCustomFormatUpgradeAfterRename or ImportRejectionReason.ExistingFileHasMoreChapters or ImportRejectionReason.FewerPages) && d.LocalWork.Works.Any(w => w.Kind == WorkKind.Volume)).ToList();

            if (claiming.Empty())
            {
                return decisions;
            }

            var seriesWorks = _workService.GetSeriesWorks(series.Id);
            var volumeIds = seriesWorks.Works.Where(w => w.Kind == WorkKind.Volume).Select(w => w.Id).Distinct().ToList();
            var taken = _workFileWorkRepository.GetByWorkIds(volumeIds).Select(l => l.WorkId).ToHashSet();
            var rejected = new Dictionary<ImportDecision, ImportDecision>();

            foreach (var decision in claiming.OrderByDescending(d => d.LocalWork.Quality, new QualityModelComparer(series.QualityProfile)).ThenByDescending(d => d.LocalWork.Size))
            {
                var localWork = decision.LocalWork;
                var volumes = localWork.Works.Where(w => w.Kind == WorkKind.Volume).ToList();

                if (volumes.Any(v => taken.Contains(v.Id)))
                {
                    var own = seriesWorks.GetMatchingEdition(series, localWork);
                    var moved = own == null ? new List<Work>() : volumes.Select(v => seriesWorks.GetCounterpart(v, own.Id)).ToList();

                    if (moved.Empty() || moved.Any(m => m == null || taken.Contains(m.Id)))
                    {
                        if (decision.Approved)
                        {
                            rejected[decision] = new ImportDecision(localWork, new ImportRejection(ImportRejectionReason.VolumeAlreadyHasFile, "Volume already has a file in this edition"));
                        }

                        continue;
                    }

                    localWork.Works = seriesWorks.DropCoveredWorks(localWork.Works.Select(w => w.Kind == WorkKind.Volume ? moved[volumes.IndexOf(w)] : w).ToList());
                    localWork.Languages = localWork.LanguageDetected || own.GetLanguage() == null ? localWork.Languages : new List<Language> { own.GetLanguage() };
                    volumes = moved;
                    _formatCalculator.UpdateChapterCustomFormats(localWork);
                    rejected[decision] = _importDecisionMaker.GetDecision(localWork, null);

                    if (!rejected[decision].Approved)
                    {
                        continue;
                    }
                }
                else if (!decision.Approved)
                {
                    continue;
                }

                taken.UnionWith(volumes.Select(v => v.Id));
            }

            return decisions.Select(d => rejected.GetValueOrDefault(d, d)).ToList();
        }
    }
}
