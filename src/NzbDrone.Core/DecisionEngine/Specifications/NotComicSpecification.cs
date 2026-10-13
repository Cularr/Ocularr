using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class NotComicSpecification : IDownloadDecisionEngineSpecification
    {
        private static readonly Regex NonComicRegex = new(@"[\(\[{]\s*(?:Light[-_. ]?Novel|Web[-_. ]?Novel|Novel|LN|WN|Audio[-_. ]?book|(?:MP3|M4B|M4A|FLAC|AAC)(?!\d))(?![a-z])[^\)\]}]*[\)\]}]|(?<![a-z0-9])(?:x26[45]|h\.?26[45]|HEVC|XviD)(?![a-z0-9])|\.(?:m4b|mp3|m4a|flac|aac|ogg|opus|mkv|mp4|avi)$",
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

            _logger.Debug("Release is a novel, audiobook or video, rejecting.");
            return DownloadSpecDecision.Reject(DownloadRejectionReason.NotComic, "Novel, audiobook or video release");
        }
    }
}
