using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Works
{
    public interface IWorkEditionService
    {
        WorkCollection GetEdition(Series series, IEnumerable<int> workIds);
    }

    public class WorkEditionService : IWorkEditionService
    {
        private readonly IWorkService _workService;

        public WorkEditionService(IWorkService workService)
        {
            _workService = workService;
        }

        public WorkCollection GetEdition(Series series, IEnumerable<int> workIds)
        {
            var ids = workIds.ToHashSet();
            var seriesWorks = _workService.GetSeriesWorks(series.Id);
            var works = seriesWorks.Works.Where(w => ids.Contains(w.Id)).ToList();

            return seriesWorks.GetEditions(works, series.SelectedCollectionId).FirstOrDefault() ??
                   seriesWorks.GetEditions(works.SelectMany(seriesWorks.GetAncestors), series.SelectedCollectionId).FirstOrDefault();
        }
    }
}
