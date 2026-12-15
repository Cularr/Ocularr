using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;

namespace NzbDrone.Core.Works
{
    public interface IWorkEditionService
    {
        WorkCollection GetEdition(Series series, IEnumerable<int> workIds);
        WorkCollection GetEdition(Series series, SeriesWorks seriesWorks, IEnumerable<int> workIds);
        Language GetEditionLanguage(Series series, IEnumerable<int> workIds);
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
            return GetEdition(series, _workService.GetSeriesWorks(series.Id), workIds);
        }

        public WorkCollection GetEdition(Series series, SeriesWorks seriesWorks, IEnumerable<int> workIds)
        {
            return GetEditions(series, seriesWorks, workIds).FirstOrDefault();
        }

        public Language GetEditionLanguage(Series series, IEnumerable<int> workIds)
        {
            var ids = workIds.ToList();

            if (ids.Count == 0)
            {
                return null;
            }

            return GetEditions(series, _workService.GetSeriesWorks(series.Id), ids, selectedAncestorOnly: true)
                .Select(e => e.GetLanguage())
                .FirstOrDefault(l => l != Language.Unknown, series.Language);
        }

        private IEnumerable<WorkCollection> GetEditions(Series series, SeriesWorks seriesWorks, IEnumerable<int> workIds, bool selectedAncestorOnly = false)
        {
            var ids = workIds.ToHashSet();
            var works = seriesWorks.Works.Where(w => ids.Contains(w.Id)).ToList();

            foreach (var edition in seriesWorks.GetEditions(works, series.SelectedCollectionId))
            {
                yield return edition;
            }

            foreach (var edition in seriesWorks.GetEditions(works.SelectMany(seriesWorks.GetAncestors), series.SelectedCollectionId))
            {
                if (!selectedAncestorOnly || edition.Id == series.SelectedCollectionId)
                {
                    yield return edition;
                }
            }
        }
    }
}
