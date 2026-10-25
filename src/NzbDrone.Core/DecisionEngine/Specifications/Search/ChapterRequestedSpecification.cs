using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.DecisionEngine.Specifications.Search
{
    public class ChapterRequestedSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public ChapterRequestedSpecification(IWorkService workService, Logger logger)
        {
            _workService = workService;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public DownloadSpecDecision IsSatisfiedBy(RemoteWork remoteWork, ReleaseDecisionInformation information)
        {
            if (information.SearchCriteria == null)
            {
                return DownloadSpecDecision.Accept();
            }

            var criteriaChapters = information.SearchCriteria.Works.Select(v => v.Id).ToList();
            var remoteWorks = remoteWork.Works.Select(v => v.Id).ToList();

            if (criteriaChapters.Intersect(remoteWorks).Empty() && !CoversRequested(remoteWork, information.SearchCriteria.Works))
            {
                _logger.Debug("Release rejected since the chapter wasn't requested: {0}", remoteWork.ParsedWorkInfo);

                if (remoteWorks.Any())
                {
                    var chapters = remoteWork.Works.OrderBy(v => v.VolumeNumber).ThenBy(v => v.Number).ToList();

                    var kind = chapters.First().Kind == WorkKind.Volume ? "Volume" : "Chapter";

                    if (chapters.Count > 1)
                    {
                        return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongChapter, $"{kind}s {FormatNumber(chapters.First())}-{FormatNumber(chapters.Last())} weren't requested");
                    }
                    else
                    {
                        return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongChapter, $"{kind} {FormatNumber(chapters.First())} wasn't requested");
                    }
                }
                else
                {
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongChapter, "Chapter wasn't requested");
                }
            }

            return DownloadSpecDecision.Accept();
        }

        private bool CoversRequested(RemoteWork remoteWork, List<Work> requested)
        {
            if (remoteWork.Series == null || remoteWork.Works.Empty())
            {
                return false;
            }

            var seriesWorks = remoteWork.SeriesWorks ?? _workService.GetSeriesWorks(remoteWork.Series.Id);

            return seriesWorks.GetCoveredIds(remoteWork.Works).Overlaps(seriesWorks.GetCoveredIds(requested));
        }

        private static string FormatNumber(Work work)
        {
            return work.NumberLabel.IsNotNullOrWhiteSpace() ? work.NumberLabel : work.Number?.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
