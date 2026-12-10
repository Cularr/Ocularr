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
        WorkCollection SelectDefault(Series series, List<WorkCollection> collections, List<WorkCollectionMember> members, bool? monitored);
        WorkCollection SelectForOrdering(Series series, Order ordering);
    }

    public class EditionSelectionService : IEditionSelectionService
    {
        private readonly IWorkService _workService;
        private readonly IQualityProfileService _qualityProfileService;
        private readonly ISeriesService _seriesService;
        private readonly IWorkCollectionRepository _collectionRepository;
        private readonly IWorkCollectionMemberRepository _memberRepository;
        private readonly Logger _logger;

        public EditionSelectionService(IWorkService workService,
                                       IQualityProfileService qualityProfileService,
                                       ISeriesService seriesService,
                                       IWorkCollectionRepository collectionRepository,
                                       IWorkCollectionMemberRepository memberRepository,
                                       Logger logger)
        {
            _workService = workService;
            _qualityProfileService = qualityProfileService;
            _seriesService = seriesService;
            _collectionRepository = collectionRepository;
            _memberRepository = memberRepository;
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
            var selected = Select(series, seriesWorks.Collections, seriesWorks.Members, fileCounts);

            if (selected == null || selected.Id == series.SelectedCollectionId)
            {
                return;
            }

            _logger.Debug("[{0}] Selecting edition {1} matching existing files", series.Title, selected.Id);

            series.SelectedCollectionId = selected.Id;
            _seriesService.UpdateSeries(series);
        }

        public WorkCollection SelectDefault(Series series, List<WorkCollection> collections, List<WorkCollectionMember> members, bool? monitored)
        {
            var selected = Select(series, collections, members, null);

            if (selected is { Monitored: false } && (monitored ?? series.AddOptions.MonitorsOnAdd()))
            {
                selected.Monitored = true;
                _collectionRepository.SetFields(selected, c => c.Monitored);
            }

            return selected;
        }

        public WorkCollection SelectForOrdering(Series series, Order ordering)
        {
            var matching = _collectionRepository.GetBySeriesId(series.Id)
                .Where(c => DefaultCollectionSelector.OrderingFor(c.Kind) == ordering)
                .ToList();

            if (matching.Empty() || matching.Any(c => c.Id == series.SelectedCollectionId))
            {
                return null;
            }

            return Select(series, matching, _memberRepository.GetBySeriesId(series.Id), null);
        }

        private WorkCollection Select(Series series, List<WorkCollection> collections, List<WorkCollectionMember> members, Dictionary<int, int> fileCounts)
        {
            var preferred = _qualityProfileService.GetAcceptableLanguages(series.QualityProfileId, series.OriginalLanguage);

            return DefaultCollectionSelector.Select(series.Ordering, collections, members, preferred, fileCounts);
        }

        private static int CountCoveredFiles(SeriesWorks seriesWorks, WorkCollection collection, HashSet<int> withFiles)
        {
            var memberIds = seriesWorks.Members.Where(m => m.CollectionId == collection.Id).Select(m => m.WorkId).ToHashSet();
            var members = seriesWorks.Works.Where(w => memberIds.Contains(w.Id));

            return seriesWorks.GetCoveredIds(members).Count(withFiles.Contains);
        }
    }
}
