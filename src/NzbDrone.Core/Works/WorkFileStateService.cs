using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using NLog;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works.Events;

namespace NzbDrone.Core.Works
{
    public interface IWorkFileStateService
    {
        void Recalculate(int seriesId);
        void Recalculate(int seriesId, IEnumerable<int> previouslySharing);
        List<int> GetSharingSeriesIds(int seriesId);
        IDisposable DeferRecalculation();
    }

    public class WorkFileStateService : IWorkFileStateService
    {
        private readonly IWorkRepository _workRepository;
        private readonly IWorkBindingRepository _bindingRepository;
        private readonly IWorkFileWorkRepository _workFileWorkRepository;
        private readonly IMediaFileRepository _mediaFileRepository;
        private readonly IWorkLinkRepository _workLinkRepository;
        private readonly IWorkCollectionMemberRepository _memberRepository;
        private readonly IWorkCollectionRepository _collectionRepository;
        private readonly IEventAggregator _eventAggregator;
        private readonly AsyncLocal<HashSet<int>> _deferred = new();
        private readonly Logger _logger;

        public WorkFileStateService(IWorkRepository workRepository,
                                    IWorkBindingRepository bindingRepository,
                                    IWorkFileWorkRepository workFileWorkRepository,
                                    IMediaFileRepository mediaFileRepository,
                                    IWorkLinkRepository workLinkRepository,
                                    IWorkCollectionMemberRepository memberRepository,
                                    IWorkCollectionRepository collectionRepository,
                                    IEventAggregator eventAggregator,
                                    Logger logger)
        {
            _workRepository = workRepository;
            _bindingRepository = bindingRepository;
            _workFileWorkRepository = workFileWorkRepository;
            _mediaFileRepository = mediaFileRepository;
            _workLinkRepository = workLinkRepository;
            _memberRepository = memberRepository;
            _collectionRepository = collectionRepository;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public IDisposable DeferRecalculation()
        {
            if (_deferred.Value != null)
            {
                return new DeferredRecalculation(this, null);
            }

            _deferred.Value = new HashSet<int>();

            return new DeferredRecalculation(this, _deferred.Value);
        }

        public List<int> GetSharingSeriesIds(int seriesId)
        {
            return _workLinkRepository.GetSharingSeriesIds(seriesId);
        }

        public void Recalculate(int seriesId, IEnumerable<int> previouslySharing)
        {
            Recalculate(seriesId);

            var recalculated = GetSharingSeriesIds(seriesId).ToHashSet();

            foreach (var id in previouslySharing.Where(id => !recalculated.Contains(id)))
            {
                Recalculate(id);
                recalculated.UnionWith(GetSharingSeriesIds(id));
            }
        }

        public void Recalculate(int seriesId)
        {
            if (_deferred.Value != null)
            {
                _deferred.Value.Add(seriesId);
                return;
            }

            UpdateFileStates(_workLinkRepository.GetSharingSeriesIds(seriesId));
        }

        private void RecalculateDeferred(HashSet<int> deferred)
        {
            var recalculated = new HashSet<int>();
            var changed = new List<Work>();

            foreach (var seriesId in deferred)
            {
                if (recalculated.Contains(seriesId))
                {
                    continue;
                }

                var seriesIds = _workLinkRepository.GetSharingSeriesIds(seriesId);
                changed.AddRange(UpdateFileStates(seriesIds));
                recalculated.UnionWith(seriesIds);
            }

            _eventAggregator.PublishEvent(new WorkFileStatesChangedEvent(recalculated.ToList(), changed));
        }

        private List<Work> UpdateFileStates(List<int> seriesIds)
        {
            var works = _workRepository.GetBySeriesIds(seriesIds).DistinctBy(w => w.Id).ToList();
            var bindings = _bindingRepository.GetBySeriesIds(seriesIds);
            var files = _mediaFileRepository.GetFilesBySeriesIds(seriesIds).ToDictionary(f => f.Id);
            var links = _workFileWorkRepository.GetBySeriesIds(seriesIds);
            var monitoredEditions = _collectionRepository.GetBySeriesIds(seriesIds).Where(c => c.Monitored).Select(c => c.Id).ToHashSet();
            var graph = new FileStateGraph(works, bindings, links, files, _memberRepository.GetBySeriesIds(seriesIds), monitoredEditions);

            var changed = works.Where(w =>
            {
                var state = graph.GetState(w);

                if (state == w.FileState)
                {
                    return false;
                }

                w.FileState = state;
                return true;
            }).ToList();

            _workRepository.SetFields(changed, w => w.FileState);

            _logger.Debug("Updated file state of {0} works for series {1}", changed.Count, string.Join(", ", seriesIds));

            return changed;
        }

        private sealed class DeferredRecalculation : IDisposable
        {
            private readonly WorkFileStateService _service;
            private readonly HashSet<int> _seriesIds;

            public DeferredRecalculation(WorkFileStateService service, HashSet<int> seriesIds)
            {
                _service = service;
                _seriesIds = seriesIds;
            }

            public void Dispose()
            {
                if (_seriesIds == null)
                {
                    return;
                }

                _service._deferred.Value = null;

                if (_seriesIds.Any())
                {
                    _service.RecalculateDeferred(_seriesIds);
                }
            }
        }
    }
}
