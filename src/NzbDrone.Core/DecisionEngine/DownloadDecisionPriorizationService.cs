using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.DecisionEngine
{
    public interface IPrioritizeDownloadDecision
    {
        List<DownloadDecision> PrioritizeDecisions(List<DownloadDecision> decisions);
    }

    public class DownloadDecisionPriorizationService : IPrioritizeDownloadDecision
    {
        private readonly IConfigService _configService;
        private readonly IDelayProfileService _delayProfileService;
        private readonly IWorkService _workService;

        public DownloadDecisionPriorizationService(IConfigService configService, IDelayProfileService delayProfileService, IWorkService workService)
        {
            _configService = configService;
            _delayProfileService = delayProfileService;
            _workService = workService;
        }

        public List<DownloadDecision> PrioritizeDecisions(List<DownloadDecision> decisions)
        {
            return decisions.Where(c => c.RemoteWork.Series != null)
                            .GroupBy(c => c.RemoteWork.Series.Id, (seriesId, downloadDecisions) =>
                                {
                                    return downloadDecisions.OrderByDescending(decision => decision, new DownloadDecisionComparer(_configService, _delayProfileService, _workService.GetSeriesWorks(seriesId)));
                                })
                            .SelectMany(c => c)
                            .Union(decisions.Where(c => c.RemoteWork.Series == null))
                            .ToList();
        }
    }
}
