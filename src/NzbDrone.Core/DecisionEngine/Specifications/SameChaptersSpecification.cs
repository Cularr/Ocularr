using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class SameChaptersSpecification
    {
        private readonly IWorkService _workService;

        public SameChaptersSpecification(IWorkService workService)
        {
            _workService = workService;
        }

        public bool IsSatisfiedBy(List<Work> chapters)
        {
            return !_workService.GetCoverage(chapters).BlockingFiles.Any();
        }
    }
}
