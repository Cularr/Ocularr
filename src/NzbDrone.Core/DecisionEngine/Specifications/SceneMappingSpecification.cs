using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class SceneMappingSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public SceneMappingSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Temporary; // Temporary till there's a mapping

        public DownloadSpecDecision IsSatisfiedBy(RemoteEpisode remoteEpisode, ReleaseDecisionInformation information)
        {
            if (remoteEpisode.SceneMapping == null)
            {
                _logger.Debug("No applicable scene mapping, skipping.");
                return DownloadSpecDecision.Accept();
            }

            // Check if the comment indicates special handling requirements
            if (remoteEpisode.SceneMapping.Comment.IsNotNullOrWhiteSpace())
            {
                var comment = remoteEpisode.SceneMapping.Comment.ToLowerInvariant();

                _logger.Debug("SceneMapping has comment: '{0}'", remoteEpisode.SceneMapping.Comment);

                // Check for ambiguous numbering indicators in comments
                if (comment.Contains("mixed") || comment.Contains("ambiguous"))
                {
                    _logger.Debug("SceneMapping indicates mixed/ambiguous numbering schemes.");
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.AmbiguousNumbering, remoteEpisode.SceneMapping.Comment);
                }

                if (comment.Contains("unknown"))
                {
                    _logger.Debug("SceneMapping has unknown numbering scheme. {0}", remoteEpisode.SceneMapping.Comment);
                }
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
