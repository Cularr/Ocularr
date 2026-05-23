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
        private readonly IConfigService _configService;
        private readonly ICustomFormatCalculationService _formatService;
        private readonly Logger _logger;

        public UpgradeDiskSpecification(UpgradableSpecification upgradableSpecification,
                                        IConfigService configService,
                                        ICustomFormatCalculationService formatService,
                                        Logger logger)
        {
            _configService = configService;
            _upgradableSpecification = upgradableSpecification;
            _formatService = formatService;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteWork subject, ReleaseDecisionInformation information)
        {
            var qualityProfile = subject.Series.QualityProfile.Value;

            if (subject.ParsedWorkInfo.FullVolume)
            {
                var totalChaptersInPack = subject.Works.Count;

                if (totalChaptersInPack == 0)
                {
                    // Should not happen, but good to guard against it.
                    return DownloadSpecDecision.Accept();
                }

                // Count missing chapters as upgradable
                var missingChaptersCount = subject.Works.Count(c => c.FileState != WorkFileState.Direct);
                var upgradedCount = missingChaptersCount;
                _logger.Debug("{0} chapters are missing from disk and are considered upgradable.", upgradedCount);

                // Filter for chapters that already exist on disk to check for quality upgrades
                var existingWorkFiles = subject.Works.Where(c => c.FileState == WorkFileState.Direct)
                                                           .SelectMany(c => c.WorkFiles.Value)
                                                           .ToList();

                // If all chapters in the pack are missing, accept it immediately.
                if (!existingWorkFiles.Any())
                {
                    _logger.Debug("All chapters in volume pack are missing, accepting.");
                    return DownloadSpecDecision.Accept();
                }

                // Check if any of the existing files can also be upgraded
                foreach (var file in existingWorkFiles)
                {
                    _logger.Debug("Comparing file quality with report. Existing file is {0}.", file.Quality);

                    if (!_upgradableSpecification.CutoffNotMet(qualityProfile,
                            file.Quality,
                            _formatService.ParseCustomFormat(file),
                            subject.ParsedWorkInfo.Quality))
                    {
                        _logger.Debug("Cutoff already met for existing file, not an upgrade.");
                        continue;
                    }

                    var customFormats = _formatService.ParseCustomFormat(file);

                    var upgradeableRejectReason = _upgradableSpecification.IsUpgradable(qualityProfile,
                        file.Quality,
                        customFormats,
                        subject.ParsedWorkInfo.Quality,
                        subject.CustomFormats);

                    if (upgradeableRejectReason == UpgradeableRejectReason.None)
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

            foreach (var file in subject.Works.Where(c => c.FileState == WorkFileState.Direct).SelectMany(c => c.WorkFiles.Value))
            {
                var decision = CheckUpgradeSpecification(file, qualityProfile, subject);
                if (decision != null)
                {
                    return decision;
                }
            }

            return DownloadSpecDecision.Accept();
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
