using System.Linq;
using NLog;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class UpgradeDiskSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly UpgradableSpecification _upgradableSpecification;
        private readonly PartialChapterUpgradableSpecification _partialChapterUpgradableSpecification;
        private readonly IConfigService _configService;
        private readonly ICustomFormatCalculationService _formatService;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public UpgradeDiskSpecification(UpgradableSpecification upgradableSpecification,
                                        PartialChapterUpgradableSpecification partialChapterUpgradableSpecification,
                                        IConfigService configService,
                                        ICustomFormatCalculationService formatService,
                                        IWorkService workService,
                                        Logger logger)
        {
            _configService = configService;
            _upgradableSpecification = upgradableSpecification;
            _partialChapterUpgradableSpecification = partialChapterUpgradableSpecification;
            _formatService = formatService;
            _workService = workService;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteWork subject, ReleaseDecisionInformation information)
        {
            var qualityProfile = subject.Series.QualityProfile.Value;

            var owned = _workService.GetCoverage(subject).ForSeries(subject.Series.Id);
            var partialIds = owned.Units
                .Where(u => u.Work.Kind == WorkKind.Chapter && (u.Work.FileState == WorkFileState.Partial || (u.Files.Any() && u.Files.All(u.PartFiles.Contains) && u.MissesPart)))
                .Select(u => u.Work.Id)
                .ToHashSet();
            var coverage = owned.ExceptOtherChapterParts(subject.ChapterPartInfo?.ChapterPartNumber);
            var partFiles = coverage.Units
                .Where(u => partialIds.Contains(u.Work.Id))
                .SelectMany(u => u.PartFiles.Where(f => !u.Work.WorkFiles.Value.Contains(f)).Concat(u.Files.Where(f => f.IsChapterPart)))
                .ToHashSet();

            if (subject.ParsedWorkInfo.FullVolume && coverage.Units.Count > 1)
            {
                var totalChaptersInPack = coverage.Units.Count;

                // Count missing chapters as upgradable
                var missingChaptersCount = coverage.Units.Count(u => u.Files.Count == 0);
                var upgradedCount = missingChaptersCount;
                _logger.Debug("{0} chapters are missing from disk and are considered upgradable.", upgradedCount);

                // Filter for chapters that already exist on disk to check for quality upgrades
                var existingChapters = coverage.Units.Where(u => u.Files.Any()).ToList();

                // If all chapters in the pack are missing, accept it immediately.
                if (!existingChapters.Any())
                {
                    _logger.Debug("All chapters in volume pack are missing, accepting.");
                    return DownloadSpecDecision.Accept();
                }

                // Check if any of the existing chapters can also be upgraded
                foreach (var chapter in existingChapters)
                {
                    if (chapter.Files.All(file => partFiles.Contains(file) ? _partialChapterUpgradableSpecification.CheckPartFile(file, qualityProfile, subject) == null : IsFileUpgradable(file, qualityProfile, subject)))
                    {
                        _logger.Debug("Existing chapter is upgradable.");
                        upgradedCount++;
                    }
                }

                var volumePackUpgrade = _configService.VolumePackUpgrade;
                var volumePackUpgradeThreshold = _configService.VolumePackUpgradeThreshold;
                _logger.Debug("Total upgradable chapters: {0} out of {1}. Volume import setting: {2}, Threshold: {3}%", upgradedCount, totalChaptersInPack, volumePackUpgrade, volumePackUpgradeThreshold);
                var upgradablePercentage = (double)upgradedCount / totalChaptersInPack * 100;
                if (volumePackUpgrade == VolumePackUpgradeType.Any)
                {
                    if (upgradedCount > 0)
                    {
                        return DownloadSpecDecision.Accept();
                    }
                }
                else
                {
                    var threshold = volumePackUpgrade == VolumePackUpgradeType.All
                        ? 100.0
                        : _configService.VolumePackUpgradeThreshold;
                    if (upgradablePercentage >= threshold)
                    {
                        return DownloadSpecDecision.Accept();
                    }
                }

                return DownloadSpecDecision.Reject(DownloadRejectionReason.DiskNotUpgrade, $"Volume pack does not meet the upgrade criteria. Upgradable: {upgradedCount}/{totalChaptersInPack} ({upgradablePercentage:0.##}%), Mode: {volumePackUpgrade}, Threshold: {volumePackUpgradeThreshold}%");
            }

            foreach (var file in coverage.AllFiles)
            {
                var decision = partFiles.Contains(file)
                    ? _partialChapterUpgradableSpecification.CheckPartFile(file, qualityProfile, subject)
                    : CheckUpgradeSpecification(file, qualityProfile, subject);
                if (decision != null)
                {
                    return decision;
                }
            }

            return DownloadSpecDecision.Accept();
        }

        private bool IsFileUpgradable(WorkFile file, NzbDrone.Core.Profiles.Qualities.QualityProfile qualityProfile, RemoteWork subject)
        {
            _logger.Debug("Comparing file quality with report. Existing file is {0}.", file.Quality);

            var customFormats = _formatService.ParseCustomFormat(file);

            if (!_upgradableSpecification.CutoffNotMet(qualityProfile,
                    file.Quality,
                    customFormats,
                    subject.ParsedWorkInfo.Quality))
            {
                _logger.Debug("Cutoff already met for existing file, not an upgrade.");
                return false;
            }

            var upgradeableRejectReason = _upgradableSpecification.IsUpgradable(qualityProfile,
                file.Quality,
                customFormats,
                subject.ParsedWorkInfo.Quality,
                subject.CustomFormats);

            return upgradeableRejectReason == UpgradeableRejectReason.None;
        }

        private DownloadSpecDecision CheckUpgradeSpecification(NzbDrone.Core.MediaFiles.WorkFile file, NzbDrone.Core.Profiles.Qualities.QualityProfile qualityProfile, RemoteWork subject)
        {
            if (file == null)
            {
                _logger.Debug("File is no longer available, skipping this file.");
                return null;
            }

            _logger.Debug("Comparing file quality with report. Existing file is {0}.", file.Quality);

            if (!_upgradableSpecification.CutoffNotMet(qualityProfile,
                    file.Quality,
                    _formatService.ParseCustomFormat(file),
                    subject.ParsedWorkInfo.Quality))
            {
                _logger.Debug("Cutoff already met, rejecting.");
                var cutoff = qualityProfile.UpgradeAllowed ? qualityProfile.Cutoff : qualityProfile.FirststAllowedQuality().Id;
                var qualityCutoff = qualityProfile.Items[qualityProfile.GetIndex(cutoff).Index];
                return DownloadSpecDecision.Reject(DownloadRejectionReason.DiskCutoffMet, "Existing file meets cutoff: {0}", qualityCutoff);
            }

            var customFormats = _formatService.ParseCustomFormat(file);
            var upgradeableRejectReason = _upgradableSpecification.IsUpgradable(qualityProfile,
                file.Quality,
                customFormats,
                subject.ParsedWorkInfo.Quality,
                subject.CustomFormats);

            switch (upgradeableRejectReason)
            {
                case UpgradeableRejectReason.None:
                    return null;

                case UpgradeableRejectReason.BetterQuality:
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.DiskHigherPreference, "Existing file on disk is of equal or higher preference: {0}", file.Quality);

                case UpgradeableRejectReason.BetterRevision:
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.DiskHigherRevision, "Existing file on disk is of equal or higher revision: {0}", file.Quality.Revision);

                case UpgradeableRejectReason.QualityCutoff:
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.DiskCutoffMet, "Existing file on disk meets quality cutoff: {0}", qualityProfile.Items[qualityProfile.GetIndex(qualityProfile.Cutoff).Index]);

                case UpgradeableRejectReason.CustomFormatCutoff:
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.DiskCustomFormatCutoffMet, "Existing file on disk meets Custom Format cutoff: {0}", qualityProfile.CutoffFormatScore);

                case UpgradeableRejectReason.CustomFormatScore:
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.DiskCustomFormatScore, "Existing file on disk has a equal or higher Custom Format score: {0}", qualityProfile.CalculateCustomFormatScore(customFormats));

                case UpgradeableRejectReason.MinCustomFormatScore:
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.DiskCustomFormatScoreIncrement, "Existing file on disk has Custom Format score within Custom Format score increment: {0}", qualityProfile.MinUpgradeFormatScore);

                case UpgradeableRejectReason.UpgradesNotAllowed:
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.DiskUpgradesNotAllowed, "Existing file on disk and Quality Profile '{0}' does not allow upgrades", qualityProfile.Name);
            }

            return null;
        }
    }
}
