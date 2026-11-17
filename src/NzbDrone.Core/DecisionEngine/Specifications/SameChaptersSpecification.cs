using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Parser.Model;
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
            var seriesId = chapters.Select(c => c.SeriesId).FirstOrDefault();

            return !_workService.GetCoverage(chapters).BlockingFiles.Any(f => f.SeriesId == seriesId);
        }

        public bool IsSatisfiedBy(RemoteWork subject)
        {
            var seriesId = subject.Works.Select(c => c.SeriesId).FirstOrDefault();

            return !_workService.GetCoverage(subject).BlockingFiles.Any(f => f.SeriesId == seriesId);
        }
    }
}
