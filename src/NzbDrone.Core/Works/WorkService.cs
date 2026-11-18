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
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Works
{
    public interface IWorkService
    {
        Work GetWork(int workId);
        List<Work> GetWorks(IEnumerable<int> workIds);
        List<Work> GetWorks(int seriesId, IEnumerable<int> workIds);
        List<Work> GetWorksBySeries(int seriesId);
        List<Work> GetWorksBySeries(List<int> seriesIds);
        List<Work> GetWorksByFileId(int workFileId);
        List<Work> GetWorksByVolume(int seriesId, int volumeNumber);
        List<Work> GetVolumeWorks(int seriesId, int volumeWorkId);
        List<Work> GetYearWorks(int seriesId, int year);
        List<Work> WorksWithFiles(int seriesId);
        SeriesWorks GetSeriesWorks(int seriesId);
        IEnumerable<int> GetWorksMissingFromDisk(int seriesId);
        SeriesWorks GetSharedSeriesWorks(int seriesId);
        SeriesWorks GetSharedSeriesWorks(int seriesId, IEnumerable<Work> works);
        SeriesWorks GetSharedSeriesWorks(RemoteWork subject);
        IEnumerable<WorkLink> GetWorkLinks(IEnumerable<int> workIds);
        List<WorkCollection> GetCollections(List<int> seriesIds);
        List<WorkCollectionMember> GetCollectionMembers(List<int> seriesIds);
        List<Work> FindWorks(int seriesId, WorkKind kind, decimal number);
        Work FindWorkByTitle(int seriesId, string releaseTitle);
        WorkCoverage GetCoverage(List<Work> works);
        WorkCoverage GetCoverage(RemoteWork subject);
        PagingSpec<Work> WorksWithoutFiles(PagingSpec<Work> pagingSpec, bool includeSpecials, HashSet<int> seriesTags = null);
        PagingSpec<Work> WorksWhereCutoffUnmet(PagingSpec<Work> pagingSpec, List<QualitiesBelowCutoff> qualitiesBelowCutoff, bool includeSpecials, HashSet<int> seriesTags = null, List<int> quality = null);
        List<Work> WorksBetweenDates(DateTime start, DateTime end, bool includeUnmonitored, bool includeSpecials);
        void UpdateWork(Work work);
        void UpdateWorks(List<Work> works);
        void UpdateLastSearchTime(List<Work> works);
        void UpdateLayout(List<Work> works);
        void SetMonitored(int seriesId, IEnumerable<int> workIds, bool monitored);
        void SetWorkMonitored(int workId, bool monitored, int? seriesId = null);
        void SetWorkMonitored(IEnumerable<int> workIds, bool monitored, bool includeBoundWorks = true, int? seriesId = null);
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
        private readonly IWorkLinkRepository _linkRepository;
        private readonly IWorkFileStateService _fileStateService;
        private readonly ISharedWorkNeighbourhood _sharedWorkNeighbourhood;
        private readonly IConfigService _configService;
        private readonly ICached<HashSet<int>> _missingFromDiskCache;
        private readonly Logger _logger;

        public WorkService(IWorkRepository workRepository,
                           IWorkCollectionRepository collectionRepository,
                           IWorkCollectionMemberRepository memberRepository,
                           IWorkBindingRepository bindingRepository,
                           IWorkLinkRepository linkRepository,
                           IWorkFileStateService fileStateService,
                           ISharedWorkNeighbourhood sharedWorkNeighbourhood,
                           IConfigService configService,
                           ICacheManager cacheManager,
                           Logger logger)
        {
            _workRepository = workRepository;
            _collectionRepository = collectionRepository;
            _memberRepository = memberRepository;
            _bindingRepository = bindingRepository;
            _linkRepository = linkRepository;
            _fileStateService = fileStateService;
            _sharedWorkNeighbourhood = sharedWorkNeighbourhood;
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

        public List<Work> GetWorks(int seriesId, IEnumerable<int> workIds)
        {
            return _workRepository.GetBySeriesId(seriesId, workIds);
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

            if (volume == null)
            {
                return new List<Work>();
            }

            var ids = seriesWorks.GetCoveredIds(new[] { volume });

            return seriesWorks.Works.Where(w => ids.Contains(w.Id)).ToList();
        }

        public List<Work> GetYearWorks(int seriesId, int year)
        {
            return _workRepository.GetBySeriesId(seriesId).Where(w => w.Kind == WorkKind.Magazine && w.InEdition && w.VolumeNumber == year).ToList();
        }

        public List<Work> WorksWithFiles(int seriesId)
        {
            return _workRepository.GetBySeriesId(seriesId).Where(w => w.HasFile).ToList();
        }

        public IEnumerable<int> GetWorksMissingFromDisk(int seriesId)
        {
            lock (_missingFromDiskCache)
            {
                return _missingFromDiskCache.Find(seriesId.ToString())?.ToList() ?? new List<int>();
            }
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

        public SeriesWorks GetSharedSeriesWorks(int seriesId)
        {
            var seriesIds = _linkRepository.GetSharingSeriesIds(seriesId).Where(id => id != seriesId).Prepend(seriesId).ToList();

            if (seriesIds.Count == 1)
            {
                return GetSeriesWorks(seriesId);
            }

            return new SeriesWorks
            {
                Works = _workRepository.GetBySeriesIds(seriesIds).OrderBy(w => w.SeriesId != seriesId).DistinctBy(w => w.Id).ToList(),
                Collections = _collectionRepository.GetBySeriesIds(seriesIds),
                Members = _memberRepository.GetBySeriesIds(seriesIds),
                Bindings = _bindingRepository.GetBySeriesIds(seriesIds)
            };
        }

        public SeriesWorks GetSharedSeriesWorks(int seriesId, IEnumerable<Work> works)
        {
            return _sharedWorkNeighbourhood.Load(seriesId, GetSeriesWorks(seriesId), works);
        }

        public SeriesWorks GetSharedSeriesWorks(RemoteWork subject)
        {
            return subject.SharedSeriesWorks ??= GetSharedSeriesWorks(subject.Series.Id, subject.Works);
        }

        public IEnumerable<WorkLink> GetWorkLinks(IEnumerable<int> workIds)
        {
            return _linkRepository.GetByWorkIds(workIds.ToList());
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
            var seriesWorks = NeedsGraph(works) ? GetSharedSeriesWorks(works.First().SeriesId, works) : null;

            return WorkCoverage.Build(works, seriesWorks, file => _workRepository.GetByWorkFileId(file.Id));
        }

        public WorkCoverage GetCoverage(RemoteWork subject)
        {
            var seriesWorks = NeedsGraph(subject.Works) ? GetSharedSeriesWorks(subject) : null;

            return WorkCoverage.Build(subject.Works, seriesWorks, file => _workRepository.GetByWorkFileId(file.Id));
        }

        private static bool NeedsGraph(List<Work> works)
        {
            return works.Any(w => w.Kind is WorkKind.Volume or WorkKind.PartialChapter || w.FileState != WorkFileState.Missing);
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

        public PagingSpec<Work> WorksWhereCutoffUnmet(PagingSpec<Work> pagingSpec, List<QualitiesBelowCutoff> qualitiesBelowCutoff, bool includeSpecials, HashSet<int> seriesTags = null, List<int> quality = null)
        {
            return _workRepository.WorksWhereCutoffUnmet(pagingSpec, qualitiesBelowCutoff, includeSpecials, seriesTags, quality);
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

        public void SetMonitored(int seriesId, IEnumerable<int> workIds, bool monitored)
        {
            _workRepository.SetMonitored(seriesId, workIds, monitored);
        }

        public void SetWorkMonitored(int workId, bool monitored, int? seriesId = null)
        {
            var work = _workRepository.Get(workId);
            work.SeriesId = seriesId ?? work.SeriesId;

            var workIds = work.Kind is WorkKind.Volume or WorkKind.Chapter or WorkKind.Magazine
                ? GetSeriesWorks(work.SeriesId).GetCoveredIds(new[] { work })
                : new HashSet<int> { work.Id };

            _workRepository.SetMonitored(work.SeriesId, workIds, monitored);

            _logger.Debug("Monitored flag for work {0} and {1} bound works set to {2}", work, workIds.Count - 1, monitored);
        }

        public void SetWorkMonitored(IEnumerable<int> workIds, bool monitored, bool includeBoundWorks = true, int? seriesId = null)
        {
            var works = _workRepository.Get(workIds).ToList();
            works.ForEach(w => w.SeriesId = seriesId ?? w.SeriesId);

            foreach (var series in works.GroupBy(w => w.SeriesId))
            {
                var ids = series.Select(w => w.Id).ToHashSet();
                var parents = series.Where(w => includeBoundWorks && w.Kind is WorkKind.Volume or WorkKind.Chapter or WorkKind.Magazine).ToList();

                if (parents.Any())
                {
                    ids.UnionWith(GetSeriesWorks(series.Key).GetCoveredIds(parents));
                }

                _workRepository.SetMonitored(series.Key, ids, monitored);
            }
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
                _workRepository.SetMonitored(workFile.SeriesId, works.Select(w => w.Id), false);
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
                    _workRepository.SetMonitored(message.Series.Id, ids, false);
                }

                _missingFromDiskCache.Remove(message.Series.Id.ToString());
            }
        }
    }
}
