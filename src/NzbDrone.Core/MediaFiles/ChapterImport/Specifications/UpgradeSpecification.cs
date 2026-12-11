using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class UpgradeSpecification : IImportDecisionEngineSpecification
    {
        private readonly IConfigService _configService;
        private readonly ICustomFormatCalculationService _formatService;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public UpgradeSpecification(IConfigService configService,
                                    ICustomFormatCalculationService formatService,
                                    IWorkService workService,
                                    Logger logger)
        {
            _configService = configService;
            _formatService = formatService;
            _workService = workService;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            var downloadPropersAndRepacks = _configService.DownloadPropersAndRepacks;
            var qualityProfile = localWork.Series.QualityProfile.Value;
            var qualityComparer = new QualityModelComparer(qualityProfile);

            foreach (var workFile in _workService.GetCoverage(localWork.Works).ForSeries(localWork.Series.Id).ExceptOtherChapterParts(localWork.ChapterPartInfo?.ChapterPartNumber).AllFiles)
            {
                var qualityCompare = qualityComparer.Compare(localWork.Quality.Quality, workFile.Quality.Quality);

                if (qualityCompare < 0)
                {
                    _logger.Debug("This file isn't a quality upgrade for all chapters. Existing quality: {0}. New Quality {1}. Skipping {2}", workFile.Quality.Quality, localWork.Quality.Quality, localWork.Path);
                    return ImportSpecDecision.Reject(ImportRejectionReason.NotQualityUpgrade, "Not an upgrade for existing chapter file(s). Existing quality: {0}. New Quality {1}.", workFile.Quality.Quality, localWork.Quality.Quality);
                }

                // Same quality, propers/repacks are preferred and it is not a revision update. Reject revision downgrade.

                if (qualityCompare == 0 &&
                    downloadPropersAndRepacks != ProperDownloadTypes.DoNotPrefer &&
                    localWork.Quality.Revision.CompareTo(workFile.Quality.Revision) < 0)
                {
                    _logger.Debug("This file isn't a quality revision upgrade for all chapters. Skipping {0}", localWork.Path);
                    return ImportSpecDecision.Reject(ImportRejectionReason.NotRevisionUpgrade, "Not a quality revision upgrade for existing chapter file(s)");
                }

                var currentFormats = _formatService.ParseCustomFormat(workFile);
                var currentFormatScore = qualityProfile.CalculateCustomFormatScore(currentFormats);
                var newFormats = localWork.CustomFormats;
                var newFormatScore = localWork.CustomFormatScore;
                var newFormatsBeforeRename = localWork.OriginalFileNameCustomFormats;
                var newFormatScoreBeforeRename = localWork.OriginalFileNameCustomFormatScore;

                if (qualityCompare == 0 && newFormatScore < currentFormatScore)
                {
                    _logger.Debug("New item's custom formats [{0}] ({1}) do not improve on [{2}] ({3}), skipping",
                        newFormats != null ? newFormats.ConcatToString() : "",
                        newFormatScore,
                        currentFormats != null ? currentFormats.ConcatToString() : "",
                        currentFormatScore);

                    if (newFormatScoreBeforeRename > currentFormatScore)
                    {
                        return ImportSpecDecision.Reject(ImportRejectionReason.NotCustomFormatUpgradeAfterRename,
                            "Not a Custom Format upgrade for existing chapter file(s). AfterRename: [{0}] ({1}) do not improve on Existing: [{2}] ({3}) even though BeforeRename: [{4}] ({5}) did.",
                            newFormats != null ? newFormats.ConcatToString() : "",
                            newFormatScore,
                            currentFormats != null ? currentFormats.ConcatToString() : "",
                            currentFormatScore,
                            newFormatsBeforeRename != null ? newFormatsBeforeRename.ConcatToString() : "",
                            newFormatScoreBeforeRename);
                    }

                    return ImportSpecDecision.Reject(ImportRejectionReason.NotCustomFormatUpgrade,
                        "Not a Custom Format upgrade for existing chapter file(s). New: [{0}] ({1}) do not improve on Existing: [{2}] ({3})",
                        newFormats != null ? newFormats.ConcatToString() : "",
                        newFormatScore,
                        currentFormats != null ? currentFormats.ConcatToString() : "",
                        currentFormatScore);
                }

                _logger.Debug("New item's custom formats [{0}] ({1}) improve on [{2}] ({3}), accepting",
                    newFormats != null ? newFormats.ConcatToString() : "",
                    newFormatScore,
                    currentFormats != null ? currentFormats.ConcatToString() : "",
                    currentFormatScore);
            }

            return ImportSpecDecision.Accept();
        }
    }
}
