using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Editions;

namespace NzbDrone.Core.Works
{
    public interface IEditionSelectionService
    {
        void SelectFromFiles(Series series);
        bool SelectFromDisk(Series series, List<LocalWork> localWorks);
        WorkCollection SelectDefault(Series series, List<WorkCollection> collections, List<WorkCollectionMember> members, bool? monitored);
        List<WorkCollection> SelectByProfile(Series series);
    }

    public class EditionSelectionService : IEditionSelectionService
    {
        private readonly IWorkService _workService;
        private readonly IEditionProfileService _editionProfileService;
        private readonly ISeriesService _seriesService;
        private readonly IWorkCollectionRepository _collectionRepository;
        private readonly IWorkCollectionMemberRepository _memberRepository;
        private readonly Logger _logger;

        public EditionSelectionService(IWorkService workService,
                                       IEditionProfileService editionProfileService,
                                       ISeriesService seriesService,
                                       IWorkCollectionRepository collectionRepository,
                                       IWorkCollectionMemberRepository memberRepository,
                                       Logger logger)
        {
            _workService = workService;
            _editionProfileService = editionProfileService;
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
            var selected = Select(series, seriesWorks.Collections, seriesWorks.Members, fileCounts).FirstOrDefault();

            if (selected == null || selected.Id == series.SelectedCollectionId)
            {
                return;
            }

            _logger.Debug("[{0}] Selecting edition {1} matching existing files", series.Title, selected.Id);

            SelectEdition(series, seriesWorks, selected);
        }

        public bool SelectFromDisk(Series series, List<LocalWork> localWorks)
        {
            var seriesWorks = _workService.GetSeriesWorks(series.Id);
            var files = localWorks.Where(l => l.Works.Any(w => w.Kind == WorkKind.Volume)).ToList();
            var fileCounts = files.Select(l => seriesWorks.GetOwnEdition(series, l)).Where(c => c != null).GroupBy(c => c.Id).ToDictionary(g => g.Key, g => g.Count());

            if (fileCounts.Empty())
            {
                return false;
            }

            var tied = seriesWorks.Collections.Where(c => fileCounts.GetValueOrDefault(c.Id) == fileCounts.Values.Max()).ToList();
            var fileVolumes = files.SelectMany(l => l.Works.Where(w => w.Kind == WorkKind.Volume)).DistinctBy(w => w.Id).ToList();
            var held = tied.ToDictionary(c => c.Id, c => CountHeldVolumes(seriesWorks, c, fileVolumes));
            var selected = Select(series, tied.Where(c => held[c.Id] == held.Values.Max()).ToList(), seriesWorks.Members, null).FirstOrDefault();

            if (selected == null || selected.Id == series.SelectedCollectionId)
            {
                return false;
            }

            _logger.Debug("[{0}] Selecting edition {1} most files on disk belong to", series.Title, selected.Id);

            SelectEdition(series, seriesWorks, selected);

            return true;
        }

        public WorkCollection SelectDefault(Series series, List<WorkCollection> collections, List<WorkCollectionMember> members, bool? monitored)
        {
            var editions = Select(series, collections, members, null);

            if (monitored ?? series.AddOptions.MonitorsOnAdd())
            {
                foreach (var edition in editions.Take(monitored.HasValue || series.AddOptions == null ? 1 : editions.Count).Where(c => !c.Monitored))
                {
                    edition.Monitored = true;
                    _collectionRepository.SetFields(edition, c => c.Monitored);
                }
            }

            return editions.FirstOrDefault();
        }

        public List<WorkCollection> SelectByProfile(Series series)
        {
            return Select(series, _collectionRepository.GetBySeriesId(series.Id), _memberRepository.GetBySeriesId(series.Id), null);
        }

        private void SelectEdition(Series series, SeriesWorks seriesWorks, WorkCollection selected)
        {
            if (!selected.Monitored && seriesWorks.Collections.Count(c => c.Monitored) > 1)
            {
                selected.Monitored = true;
                _collectionRepository.SetFields(selected, c => c.Monitored);
            }

            series.SelectedCollectionId = selected.Id;
            _seriesService.UpdateSeries(series);
        }

        private List<WorkCollection> Select(Series series, List<WorkCollection> collections, List<WorkCollectionMember> members, Dictionary<int, int> fileCounts)
        {
            return DefaultCollectionSelector.Select(series, collections, members, _editionProfileService.GetOrDefault(series.EditionProfileId), fileCounts);
        }

        private static int CountHeldVolumes(SeriesWorks seriesWorks, WorkCollection collection, List<Work> volumes)
        {
            return volumes.Select(v => seriesWorks.GetCounterpart(v, collection.Id)).Where(c => c != null).DistinctBy(c => c.Id).Count();
        }

        private static int CountCoveredFiles(SeriesWorks seriesWorks, WorkCollection collection, HashSet<int> withFiles)
        {
            var memberIds = seriesWorks.GetMemberIds(collection.Id);
            var members = seriesWorks.Works.Where(w => memberIds.Contains(w.Id));

            return seriesWorks.GetCoveredIds(members).Count(withFiles.Contains);
        }
    }
}
