using System;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class VolumePackOnlySpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public VolumePackOnlySpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteEpisode subject, ReleaseDecisionInformation information)
        {
            var searchCriteria = information.SearchCriteria;

            if (searchCriteria == null || searchCriteria.Episodes.Count == 1)
            {
                return DownloadSpecDecision.Accept();
            }

            if (subject.Release.VolumeSearchMaximumSingleEpisodeAge > 0)
            {
                if (subject.Series.SeriesType == SeriesTypes.Standard && !subject.ParsedEpisodeInfo.FullVolume && subject.Episodes.Count >= 1)
                {
                    // test against episodes of the same volume in the current search, and make sure they have an air date
                    var subset = searchCriteria.Episodes.Where(e => e.ReleaseDateUtc.HasValue && e.VolumeNumber == subject.Episodes.First().VolumeNumber).ToList();

                    if (subset.Count > 0 && subset.Max(e => e.ReleaseDateUtc).Value.Before(DateTime.UtcNow - TimeSpan.FromDays(subject.Release.VolumeSearchMaximumSingleEpisodeAge)))
                    {
                        _logger.Debug("Release {0}: last episode in this volume released more than {1} days ago, volume pack required.", subject.Release.Title, subject.Release.VolumeSearchMaximumSingleEpisodeAge);
                        return DownloadSpecDecision.Reject(DownloadRejectionReason.NotVolumePack, "Last episode in this volume released more than {0} days ago, volume pack required.", subject.Release.VolumeSearchMaximumSingleEpisodeAge);
                    }
                }
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
