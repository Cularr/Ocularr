using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Profiles.Qualities;

namespace NzbDrone.Core.Works
{
    public interface IEditionSelectionService
    {
        void SelectFromFiles(Series series);
    }

    public class EditionSelectionService : IEditionSelectionService
    {
        private readonly IWorkService _workService;
        private readonly IQualityProfileService _qualityProfileService;
        private readonly ISeriesService _seriesService;
        private readonly Logger _logger;

        public EditionSelectionService(IWorkService workService,
                                       IQualityProfileService qualityProfileService,
                                       ISeriesService seriesService,
                                       Logger logger)
        {
            _workService = workService;
            _qualityProfileService = qualityProfileService;
            _seriesService = seriesService;
            _logger = logger;
        }

        public void SelectFromFiles(Series series)
        {
            var withFiles = _workService.WorksWithFiles(series.Id).Where(w => w.FileState == WorkFileState.Direct).Select(w => w.Id).ToHashSet();

            if (withFiles.Empty())
            {
                return;
            }

            var seriesWorks = _workService.GetSeriesWorks(series.Id);
            var fileCounts = seriesWorks.Collections.ToDictionary(c => c.Id, c => CountCoveredFiles(seriesWorks, c, withFiles));
            var preferred = _qualityProfileService.GetAcceptableLanguages(series.QualityProfileId, series.OriginalLanguage);
            var selected = DefaultCollectionSelector.Select(series.Ordering, seriesWorks.Collections, seriesWorks.Members, preferred, fileCounts);

            if (selected == null || selected.Id == series.SelectedCollectionId)
            {
                return;
            }

            _logger.Debug("[{0}] Selecting edition {1} matching existing files", series.Title, selected.Id);

            series.SelectedCollectionId = selected.Id;
            _seriesService.UpdateSeries(series);
        }

        private static int CountCoveredFiles(SeriesWorks seriesWorks, WorkCollection collection, HashSet<int> withFiles)
        {
            var memberIds = seriesWorks.Members.Where(m => m.CollectionId == collection.Id).Select(m => m.WorkId).ToHashSet();
            var members = seriesWorks.Works.Where(w => memberIds.Contains(w.Id));

            return seriesWorks.GetCoveredIds(members).Count(withFiles.Contains);
        }
    }
}
