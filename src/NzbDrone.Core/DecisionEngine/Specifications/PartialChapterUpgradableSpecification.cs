using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class PartialChapterUpgradableSpecification
    {
        private readonly IConfigService _configService;
        private readonly ICustomFormatCalculationService _formatService;

        public PartialChapterUpgradableSpecification(IConfigService configService, ICustomFormatCalculationService formatService)
        {
            _configService = configService;
            _formatService = formatService;
        }

        public DownloadSpecDecision CheckPartFile(WorkFile file, QualityProfile qualityProfile, RemoteWork subject)
        {
            var qualityCompare = new QualityModelComparer(qualityProfile).Compare(subject.ParsedWorkInfo.Quality.Quality, file.Quality.Quality);

            if (qualityCompare < 0)
            {
                return DownloadSpecDecision.Reject(DownloadRejectionReason.DiskHigherPreference, "Existing file on disk is of equal or higher preference: {0}", file.Quality);
            }

            if (qualityCompare == 0 &&
                _configService.DownloadPropersAndRepacks != ProperDownloadTypes.DoNotPrefer &&
                subject.ParsedWorkInfo.Quality.Revision.CompareTo(file.Quality.Revision) < 0)
            {
                return DownloadSpecDecision.Reject(DownloadRejectionReason.DiskHigherRevision, "Existing file on disk is of equal or higher revision: {0}", file.Quality.Revision);
            }

            var currentScore = qualityProfile.CalculateCustomFormatScore(_formatService.ParseCustomFormat(file));

            if (qualityCompare == 0 && qualityProfile.CalculateCustomFormatScore(subject.CustomFormats) < currentScore)
            {
                return DownloadSpecDecision.Reject(DownloadRejectionReason.DiskCustomFormatScore, "Existing file on disk has a equal or higher Custom Format score: {0}", currentScore);
            }

            return null;
        }
    }
}
