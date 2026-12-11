using NLog;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public interface IUnsortedUpgradeSpecification
    {
        ImportSpecDecision IsSatisfiedBy(LocalWork localWork);
    }

    public class UnsortedUpgradeSpecification : IUnsortedUpgradeSpecification
    {
        private readonly IUpgradableSpecification _upgradableSpecification;
        private readonly ICustomFormatCalculationService _formatService;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public UnsortedUpgradeSpecification(IUpgradableSpecification upgradableSpecification,
                                            ICustomFormatCalculationService formatService,
                                            IWorkService workService,
                                            Logger logger)
        {
            _upgradableSpecification = upgradableSpecification;
            _formatService = formatService;
            _workService = workService;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalWork localWork)
        {
            var qualityProfile = localWork.Series.QualityProfile.Value;

            foreach (var workFile in _workService.GetCoverage(localWork.Works).ForSeries(localWork.Series.Id).ExceptOtherChapterParts(localWork.ChapterPartInfo?.ChapterPartNumber).AllFiles)
            {
                var customFormats = _formatService.ParseCustomFormat(workFile, localWork.Series);
                var reason = _upgradableSpecification.IsUpgradable(qualityProfile, workFile.Quality, customFormats, localWork.Quality, localWork.CustomFormats);

                if (reason != UpgradeableRejectReason.None)
                {
                    _logger.Debug("{0} in the unsorted folder is not an upgrade for {1}: {2}", localWork.Path, workFile, reason);
                    return ImportSpecDecision.Reject(ImportRejectionReason.NotQualityUpgrade, "Not an upgrade for existing chapter file(s): {0}", reason);
                }

                if (!_upgradableSpecification.IsUpgradeAllowed(qualityProfile, workFile.Quality, customFormats, localWork.Quality, localWork.CustomFormats))
                {
                    _logger.Debug("{0} in the unsorted folder would upgrade {1}, but upgrades are disabled", localWork.Path, workFile);
                    return ImportSpecDecision.Reject(ImportRejectionReason.NotQualityUpgrade, "Not an upgrade for existing chapter file(s): {0}", UpgradeableRejectReason.UpgradesNotAllowed);
                }
            }

            return ImportSpecDecision.Accept();
        }
    }
}
