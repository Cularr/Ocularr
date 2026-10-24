using System.Linq;
using NLog;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class MultiVolumeSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public MultiVolumeSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteWork subject, ReleaseDecisionInformation information)
        {
            if (subject.ParsedWorkInfo.IsMultiVolume && !MatchedVolumes(subject))
            {
                _logger.Debug("Multi-volume release {0} rejected. Not every volume matched a volume work", subject.Release.Title);
                return DownloadSpecDecision.Reject(DownloadRejectionReason.MultiVolume, "Not every volume of the multi-volume release matched a volume");
            }

            return DownloadSpecDecision.Accept();
        }

        private static bool MatchedVolumes(RemoteWork subject)
        {
            var others = subject.Works.Where(w => w.Kind != WorkKind.Volume).ToList();

            return subject.Works.Any(w => w.Kind == WorkKind.Volume) &&
                   (others.Count == 0 || (subject.ParsedWorkInfo.PackChapterNumbers.Any() && others.All(w => w.Kind == WorkKind.Chapter)));
        }
    }
}
