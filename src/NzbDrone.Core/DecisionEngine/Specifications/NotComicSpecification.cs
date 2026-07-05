using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class NotComicSpecification : IDownloadDecisionEngineSpecification
    {
        private static readonly Regex NonComicRegex = new(@"[\(\[{]\s*(?:Light[-_. ]?Novel|Web[-_. ]?Novel|Novel|LN|WN|Audio[-_. ]?book)(?![a-z])[^\)\]}]*[\)\]}]|\.(?:m4b|mp3)$",
                                                          RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private readonly Logger _logger;

        public NotComicSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteWork subject, ReleaseDecisionInformation information)
        {
            if (subject.Release?.Title == null || !NonComicRegex.IsMatch(subject.Release.Title))
            {
                return DownloadSpecDecision.Accept();
            }

            _logger.Debug("Release is a novel or audiobook, rejecting.");
            return DownloadSpecDecision.Reject(DownloadRejectionReason.NotComic, "Novel or audiobook release");
        }
    }
}
