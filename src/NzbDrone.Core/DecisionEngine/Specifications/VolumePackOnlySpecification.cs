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

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteChapter subject, ReleaseDecisionInformation information)
        {
            var searchCriteria = information.SearchCriteria;

            if (searchCriteria == null || searchCriteria.Chapters.Count == 1)
            {
                return DownloadSpecDecision.Accept();
            }

            if (subject.Release.VolumeSearchMaximumSingleChapterAge > 0)
            {
                if (subject.Series.Ordering == Order.Hierarchical && !subject.ParsedChapterInfo.FullVolume && subject.Chapters.Count >= 1)
                {
                    // test against chapters of the same volume in the current search, and make sure they have an air date
                    var subset = searchCriteria.Chapters.Where(e => e.ReleaseDateUtc.HasValue && e.VolumeNumber == subject.Chapters.First().VolumeNumber).ToList();

                    if (subset.Count > 0 && subset.Max(e => e.ReleaseDateUtc).Value.Before(DateTime.UtcNow - TimeSpan.FromDays(subject.Release.VolumeSearchMaximumSingleChapterAge)))
                    {
                        _logger.Debug("Release {0}: last chapter in this volume released more than {1} days ago, volume pack required.", subject.Release.Title, subject.Release.VolumeSearchMaximumSingleChapterAge);
                        return DownloadSpecDecision.Reject(DownloadRejectionReason.NotVolumePack, "Last chapter in this volume released more than {0} days ago, volume pack required.", subject.Release.VolumeSearchMaximumSingleChapterAge);
                    }
                }
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
