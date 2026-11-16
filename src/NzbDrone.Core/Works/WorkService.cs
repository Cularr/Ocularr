using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Works
{
    public interface IWorkService
    {
        Work GetWork(int workId);
        List<Work> GetWorks(IEnumerable<int> workIds);
        List<Work> GetWorksBySeries(int seriesId);
        List<Work> GetWorksBySeries(List<int> seriesIds);
        List<Work> GetWorksByFileId(int workFileId);
        List<Work> GetWorksByVolume(int seriesId, int volumeNumber);
        List<Work> GetVolumeWorks(int seriesId, int volumeWorkId);
        List<Work> GetYearWorks(int seriesId, int year);
        List<Work> WorksWithFiles(int seriesId);
        SeriesWorks GetSeriesWorks(int seriesId);
        List<WorkCollection> GetCollections(List<int> seriesIds);
        List<WorkCollectionMember> GetCollectionMembers(List<int> seriesIds);
        List<Work> FindWorks(int seriesId, WorkKind kind, decimal number);
        Work FindWorkByTitle(int seriesId, string releaseTitle);
        WorkCoverage GetCoverage(List<Work> works);
        PagingSpec<Work> WorksWithoutFiles(PagingSpec<Work> pagingSpec, bool includeSpecials, HashSet<int> seriesTags = null);
        PagingSpec<Work> WorksWhereCutoffUnmet(PagingSpec<Work> pagingSpec, List<QualitiesBelowCutoff> qualitiesBelowCutoff, HashSet<int> seriesTags = null, List<int> quality = null);
        List<Work> WorksBetweenDates(DateTime start, DateTime end, bool includeUnmonitored, bool includeSpecials);
        void UpdateWork(Work work);
        void UpdateWorks(List<Work> works);
        void UpdateLastSearchTime(List<Work> works);
        void UpdateLayout(List<Work> works);
        void SetMonitored(IEnumerable<int> workIds, bool monitored);
        void SetWorkMonitored(int workId, bool monitored);
        void SetWorkMonitored(IEnumerable<int> workIds, bool monitored, bool includeBoundWorks = true);
    }

    public class WorkService : IWorkService,
                               IHandle<WorkFileAddedEvent>,
                               IHandle<WorkFileDeletedEvent>,
                               IHandleAsync<SeriesScannedEvent>
    {
        private readonly IWorkRepository _workRepository;
        private readonly IWorkCollectionRepository _collectionRepository;
        private readonly IWorkCollectionMemberRepository _memberRepository;
        private readonly IWorkBindingRepository _bindingRepository;
        private readonly IWorkFileStateService _fileStateService;
        private readonly IConfigService _configService;
        private readonly ICached<HashSet<int>> _missingFromDiskCache;
        private readonly Logger _logger;

        public WorkService(IWorkRepository workRepository,
                           IWorkCollectionRepository collectionRepository,
                           IWorkCollectionMemberRepository memberRepository,
                           IWorkBindingRepository bindingRepository,
                           IWorkFileStateService fileStateService,
                           IConfigService configService,
                           ICacheManager cacheManager,
                           Logger logger)
        {
            _workRepository = workRepository;
            _collectionRepository = collectionRepository;
            _memberRepository = memberRepository;
            _bindingRepository = bindingRepository;
            _fileStateService = fileStateService;
            _configService = configService;
            _missingFromDiskCache = cacheManager.GetCache<HashSet<int>>(GetType());
            _logger = logger;
        }

        public Work GetWork(int workId)
        {
            return _workRepository.Get(workId);
        }

        public List<Work> GetWorks(IEnumerable<int> workIds)
        {
            return _workRepository.Get(workIds).ToList();
        }

        public List<Work> GetWorksBySeries(int seriesId)
        {
            return _workRepository.GetBySeriesId(seriesId);
        }

        public List<Work> GetWorksBySeries(List<int> seriesIds)
        {
            return _workRepository.GetBySeriesIds(seriesIds);
        }

        public List<Work> GetWorksByFileId(int workFileId)
        {
            return _workRepository.GetByWorkFileId(workFileId);
        }

        public List<Work> GetWorksByVolume(int seriesId, int volumeNumber)
        {
            return _workRepository.GetBySeriesId(seriesId).Where(w => w.VolumeNumber == volumeNumber).ToList();
        }

        public List<Work> GetVolumeWorks(int seriesId, int volumeWorkId)
        {
            var seriesWorks = GetSeriesWorks(seriesId);
            var volume = seriesWorks.Works.SingleOrDefault(w => w.Id == volumeWorkId && w.Kind == WorkKind.Volume);

            return volume == null ? new List<Work>() : seriesWorks.GetChildren(volume).Prepend(volume).ToList();
        }

        public List<Work> GetYearWorks(int seriesId, int year)
        {
            return _workRepository.GetBySeriesId(seriesId).Where(w => w.Kind == WorkKind.Magazine && w.InEdition && w.VolumeNumber == year).ToList();
        }

        public List<Work> WorksWithFiles(int seriesId)
        {
            return _workRepository.GetBySeriesId(seriesId).Where(w => w.HasFile).ToList();
        }

        public SeriesWorks GetSeriesWorks(int seriesId)
        {
            return new SeriesWorks
            {
                Works = _workRepository.GetBySeriesId(seriesId),
                Collections = _collectionRepository.GetBySeriesId(seriesId),
                Members = _memberRepository.GetBySeriesId(seriesId),
                Bindings = _bindingRepository.GetBySeriesId(seriesId)
            };
        }

        public List<WorkCollection> GetCollections(List<int> seriesIds)
        {
            return _collectionRepository.GetBySeriesIds(seriesIds);
        }

        public List<WorkCollectionMember> GetCollectionMembers(List<int> seriesIds)
        {
            return _memberRepository.GetBySeriesIds(seriesIds);
        }

        public List<Work> FindWorks(int seriesId, WorkKind kind, decimal number)
        {
            return _workRepository.GetBySeriesId(seriesId).Where(w => w.Kind == kind && w.MatchesNumber(number)).ToList();
        }

        public WorkCoverage GetCoverage(List<Work> works)
        {
            var needsGraph = works.Any(w => w.Kind == WorkKind.Volume || w.FileState != WorkFileState.Missing);
            var seriesWorks = needsGraph ? GetSeriesWorks(works.First().SeriesId) : null;

            return WorkCoverage.Build(works, seriesWorks, file => _workRepository.GetByWorkFileId(file.Id));
        }

        public Work FindWorkByTitle(int seriesId, string releaseTitle)
        {
            var normalizedReleaseTitle = Parser.Parser.NormalizeChapterTitle(releaseTitle);
            var cleanNormalizedReleaseTitle = Parser.Parser.CleanSeriesTitle(normalizedReleaseTitle);
            var works = _workRepository.GetBySeriesId(seriesId).Where(w => w.CountType == WorkCountType.Extra && w.Title.IsNotNullOrWhiteSpace());

            var possibleMatches = works.SelectMany(
                work => new[]
                {
                    new
                    {
                        Position = normalizedReleaseTitle.IndexOf(Parser.Parser.NormalizeChapterTitle(work.Title), StringComparison.CurrentCultureIgnoreCase),
                        Length = Parser.Parser.NormalizeChapterTitle(work.Title).Length,
                        Work = work
                    },
                    new
                    {
                        Position = cleanNormalizedReleaseTitle.IndexOf(Parser.Parser.CleanSeriesTitle(Parser.Parser.NormalizeChapterTitle(work.Title)), StringComparison.CurrentCultureIgnoreCase),
                        Length = Parser.Parser.NormalizeChapterTitle(work.Title).Length,
                        Work = work
                    }
                });

            var matches = possibleMatches
                                .Where(e => e.Work.Title.Length > 0 && e.Position >= 0)
                                .OrderBy(e => e.Position)
                                .ThenByDescending(e => e.Length)
                                .ToList();

            if (matches.Any())
            {
                return matches.First().Work;
            }

            return null;
        }

        public PagingSpec<Work> WorksWithoutFiles(PagingSpec<Work> pagingSpec, bool includeSpecials, HashSet<int> seriesTags = null)
        {
            return _workRepository.WorksWithoutFiles(pagingSpec, includeSpecials, seriesTags);
        }

        public PagingSpec<Work> WorksWhereCutoffUnmet(PagingSpec<Work> pagingSpec, List<QualitiesBelowCutoff> qualitiesBelowCutoff, HashSet<int> seriesTags = null, List<int> quality = null)
        {
            return _workRepository.WorksWhereCutoffUnmet(pagingSpec, qualitiesBelowCutoff, seriesTags, quality);
        }

        public List<Work> WorksBetweenDates(DateTime start, DateTime end, bool includeUnmonitored, bool includeSpecials)
        {
            return _workRepository.WorksBetweenDates(start.ToUniversalTime(), end.ToUniversalTime(), includeUnmonitored, includeSpecials);
        }

        public void UpdateWork(Work work)
        {
            _workRepository.Update(work);
        }

        public void UpdateWorks(List<Work> works)
        {
            _workRepository.UpdateMany(works);
        }

        public void UpdateLastSearchTime(List<Work> works)
        {
            _workRepository.SetFields(works, w => w.LastSearchTime);
        }

        public void UpdateLayout(List<Work> works)
        {
            _workRepository.SetFields(works, w => w.VolumeNumber, w => w.AbsoluteNumber, w => w.InEdition);
        }

        public void SetMonitored(IEnumerable<int> workIds, bool monitored)
        {
            _workRepository.SetMonitored(workIds, monitored);
        }

        public void SetWorkMonitored(int workId, bool monitored)
        {
            var work = _workRepository.Get(workId);
            var workIds = new List<int> { work.Id };

            if (work.Kind == WorkKind.Volume)
            {
                workIds.AddRange(_bindingRepository.GetBySeriesId(work.SeriesId).Where(b => b.ParentWorkId == work.Id).Select(b => b.ChildWorkId));
            }

            _workRepository.SetMonitored(workIds, monitored);

            _logger.Debug("Monitored flag for work {0} and {1} bound works set to {2}", work, workIds.Count - 1, monitored);
        }

        public void SetWorkMonitored(IEnumerable<int> workIds, bool monitored, bool includeBoundWorks = true)
        {
            var works = _workRepository.Get(workIds).ToList();
            var ids = works.Select(w => w.Id).ToHashSet();

            foreach (var seriesVolumes in works.Where(w => includeBoundWorks && w.Kind == WorkKind.Volume).GroupBy(w => w.SeriesId))
            {
                var volumeIds = seriesVolumes.Select(w => w.Id).ToHashSet();
                ids.UnionWith(_bindingRepository.GetBySeriesId(seriesVolumes.Key).Where(b => volumeIds.Contains(b.ParentWorkId)).Select(b => b.ChildWorkId));
            }

            _workRepository.SetMonitored(ids, monitored);
        }

        public void Handle(WorkFileAddedEvent message)
        {
            var workFile = message.WorkFile;

            lock (_missingFromDiskCache)
            {
                _missingFromDiskCache.Find(workFile.SeriesId.ToString())?.ExceptWith((workFile.Works?.Value ?? new List<Work>()).Select(w => w.Id));
            }

            _fileStateService.Recalculate(workFile.SeriesId);
        }

        public void Handle(WorkFileDeletedEvent message)
        {
            var workFile = message.WorkFile;
            var works = workFile.Works?.Value ?? new List<Work>();
            var unmonitor = _configService.AutoUnmonitorPreviouslyDownloadedChapters;

            if (unmonitor && message.Reason == DeleteMediaFileReason.MissingFromDisk)
            {
                lock (_missingFromDiskCache)
                {
                    var ids = _missingFromDiskCache.Get(workFile.SeriesId.ToString(), () => new HashSet<int>());
                    ids.UnionWith(works.Select(w => w.Id));
                }
            }
            else if (unmonitor &&
                     message.Reason != DeleteMediaFileReason.Upgrade &&
                     message.Reason != DeleteMediaFileReason.ManualOverride)
            {
                _workRepository.SetMonitored(works.Select(w => w.Id), false);
            }

            _fileStateService.Recalculate(workFile.SeriesId);
        }

        public void HandleAsync(SeriesScannedEvent message)
        {
            lock (_missingFromDiskCache)
            {
                var ids = _missingFromDiskCache.Find(message.Series.Id.ToString());

                if (ids?.Any() == true)
                {
                    _workRepository.SetMonitored(ids, false);
                }

                _missingFromDiskCache.Remove(message.Series.Id.ToString());
            }
        }
    }
}
