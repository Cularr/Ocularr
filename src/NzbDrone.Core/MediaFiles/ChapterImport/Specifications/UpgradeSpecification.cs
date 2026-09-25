using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class UpgradeSpecification : IImportDecisionEngineSpecification
    {
        private readonly IConfigService _configService;
        private readonly ICustomFormatCalculationService _formatService;
        private readonly Logger _logger;

        public UpgradeSpecification(IConfigService configService,
                                    ICustomFormatCalculationService formatService,
                                    Logger logger)
        {
            _configService = configService;
            _formatService = formatService;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            var downloadPropersAndRepacks = _configService.DownloadPropersAndRepacks;
            var qualityProfile = localChapter.Series.QualityProfile.Value;
            var qualityComparer = new QualityModelComparer(qualityProfile);

            foreach (var chapter in localChapter.Chapters.Where(e => e.ChapterFileId > 0))
            {
                var chapterFile = chapter.ChapterFile.Value;

                if (chapterFile == null)
                {
                    _logger.Trace("Unable to get chapter file details from the DB. ChapterId: {0} ChapterFileId: {1}", chapter.Id, chapter.ChapterFileId);
                    continue;
                }

                var qualityCompare = qualityComparer.Compare(localChapter.Quality.Quality, chapterFile.Quality.Quality);

                if (qualityCompare < 0)
                {
                    _logger.Debug("This file isn't a quality upgrade for all chapters. Existing quality: {0}. New Quality {1}. Skipping {2}", chapterFile.Quality.Quality, localChapter.Quality.Quality, localChapter.Path);
                    return ImportSpecDecision.Reject(ImportRejectionReason.NotQualityUpgrade, "Not an upgrade for existing chapter file(s). Existing quality: {0}. New Quality {1}.", chapterFile.Quality.Quality, localChapter.Quality.Quality);
                }

                // Same quality, propers/repacks are preferred and it is not a revision update. Reject revision downgrade.

                if (qualityCompare == 0 &&
                    downloadPropersAndRepacks != ProperDownloadTypes.DoNotPrefer &&
                    localChapter.Quality.Revision.CompareTo(chapterFile.Quality.Revision) < 0)
                {
                    _logger.Debug("This file isn't a quality revision upgrade for all chapters. Skipping {0}", localChapter.Path);
                    return ImportSpecDecision.Reject(ImportRejectionReason.NotRevisionUpgrade, "Not a quality revision upgrade for existing chapter file(s)");
                }

                var currentFormats = _formatService.ParseCustomFormat(chapterFile);
                var currentFormatScore = qualityProfile.CalculateCustomFormatScore(currentFormats);
                var newFormats = localChapter.CustomFormats;
                var newFormatScore = localChapter.CustomFormatScore;
                var newFormatsBeforeRename = localChapter.OriginalFileNameCustomFormats;
                var newFormatScoreBeforeRename = localChapter.OriginalFileNameCustomFormatScore;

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
