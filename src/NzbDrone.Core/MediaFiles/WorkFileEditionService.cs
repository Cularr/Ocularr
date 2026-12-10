using System.Collections.Generic;
using System.Linq;
using System.Net;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles.ChapterImport.Manual;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works;
using NzbDrone.Core.Works.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IWorkFileEditionService
    {
        void MoveToEdition(List<int> workFileIds, int collectionId);
        List<ManualImportFile> Reassign(List<ManualImportFile> files);
    }

    public class WorkFileEditionService : IWorkFileEditionService
    {
        private readonly IMediaFileService _mediaFileService;
        private readonly ISeriesService _seriesService;
        private readonly IWorkService _workService;
        private readonly IWorkFileWorkRepository _workFileWorkRepository;
        private readonly IWorkFileStateService _fileStateService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public WorkFileEditionService(IMediaFileService mediaFileService,
                                      ISeriesService seriesService,
                                      IWorkService workService,
                                      IWorkFileWorkRepository workFileWorkRepository,
                                      IWorkFileStateService fileStateService,
                                      IEventAggregator eventAggregator,
                                      Logger logger)
        {
            _mediaFileService = mediaFileService;
            _seriesService = seriesService;
            _workService = workService;
            _workFileWorkRepository = workFileWorkRepository;
            _fileStateService = fileStateService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void MoveToEdition(List<int> workFileIds, int collectionId)
        {
            Apply(_mediaFileService.Get(workFileIds)
                                   .GroupBy(f => f.SeriesId)
                                   .Select(g => PlanMove(g.Key, g.ToList(), collectionId))
                                   .ToList());
        }

        public List<ManualImportFile> Reassign(List<ManualImportFile> files)
        {
            var refused = new List<ManualImportFile>();

            Apply(files.GroupBy(f => f.SeriesId)
                       .Select(g => PlanReassign(g.Key, g.ToList(), refused))
                       .ToList());

            return refused;
        }

        private void Apply(List<EditionMove> plannedMoves)
        {
            var moves = plannedMoves.Where(m => m.Removed.Any() || m.Added.Any()).ToList();

            foreach (var move in moves)
            {
                var workFiles = GetVolumeNumberChanges(move);

                _workFileWorkRepository.ReplaceLinks(move.Removed, move.Added);

                if (workFiles.Any())
                {
                    _mediaFileService.Update(workFiles);
                }

                _fileStateService.Recalculate(move.SeriesId);

                _logger.Debug("Relinked {0} work file links of series {1}", move.Added.Count, move.SeriesId);
            }

            if (moves.Any())
            {
                var works = moves.SelectMany(m => m.Removed.Concat(m.Added).Select(l => new Work { Id = l.WorkId, SeriesId = m.SeriesId })).ToList();

                _eventAggregator.PublishEvent(new WorkFileStatesChangedEvent(moves.Select(m => m.SeriesId).ToList(), works));
            }
        }

        private List<WorkFile> GetVolumeNumberChanges(EditionMove move)
        {
            var works = move.SeriesWorks.Works.DistinctBy(w => w.Id).ToDictionary(w => w.Id);
            var removedIds = move.Removed.Select(l => l.Id).ToHashSet();
            var changed = new List<WorkFile>();

            foreach (var workFile in _mediaFileService.Get(move.Added.Select(l => l.WorkFileId).Distinct().ToList()))
            {
                var volumeNumbers = _workFileWorkRepository.GetByWorkFileId(workFile.Id)
                                                           .Where(l => !removedIds.Contains(l.Id))
                                                           .Concat(move.Added.Where(l => l.WorkFileId == workFile.Id))
                                                           .Where(l => works.ContainsKey(l.WorkId))
                                                           .Select(l => works[l.WorkId].VolumeNumber ?? 0)
                                                           .ToList();

                if (volumeNumbers.Any() && workFile.VolumeNumber != volumeNumbers.Min())
                {
                    workFile.VolumeNumber = volumeNumbers.Min();
                    changed.Add(workFile);
                }
            }

            return changed;
        }

        private EditionMove PlanMove(int seriesId, List<WorkFile> workFiles, int collectionId)
        {
            var seriesWorks = _workService.GetSeriesWorks(seriesId);
            var volumes = seriesWorks.Works.Where(w => w.Kind == WorkKind.Volume).DistinctBy(w => w.Id).ToDictionary(w => w.Id);
            var move = new EditionMove { SeriesId = seriesId, SeriesWorks = seriesWorks };
            var sources = new Dictionary<int, int>();
            var claims = new Dictionary<int, int>();
            var claimants = new Dictionary<int, int>();

            foreach (var workFile in workFiles)
            {
                var links = _workFileWorkRepository.GetByWorkFileId(workFile.Id);

                foreach (var link in links.Where(l => volumes.ContainsKey(l.WorkId)))
                {
                    var target = seriesWorks.GetCounterpart(volumes[link.WorkId], collectionId) ?? throw NoMatch(workFile);

                    claimants.TryAdd(target.Id, workFile.Id);

                    if (!claims.TryAdd(target.Id, link.WorkId) && claims[target.Id] != link.WorkId && claimants[target.Id] != workFile.Id)
                    {
                        throw new NzbDroneClientException(HttpStatusCode.BadRequest, "{0} would share a volume with another selected file", workFile.RelativePath);
                    }

                    if (target.Id != link.WorkId)
                    {
                        move.Relink(link, target.Id, links);
                        sources[target.Id] = link.WorkId;
                    }
                }
            }

            var movingIds = workFiles.Select(f => f.Id).ToHashSet();
            var occupantIds = _workFileWorkRepository.GetByWorkIds(sources.Keys.ToList()).Select(l => l.WorkFileId).Where(id => !movingIds.Contains(id)).ToHashSet();

            if (occupantIds.Any())
            {
                SwapOccupants(seriesWorks, volumes, move, sources, movingIds, occupantIds, collectionId);
            }

            DropCoveredLinks(seriesWorks, volumes, move);

            return move;
        }

        private void DropCoveredLinks(SeriesWorks seriesWorks, Dictionary<int, Work> volumes, EditionMove move)
        {
            foreach (var workFileId in move.Added.Select(l => l.WorkFileId).Distinct().ToList())
            {
                var kept = _workFileWorkRepository.GetByWorkFileId(workFileId).Where(l => move.Removed.All(r => r.Id != l.Id)).ToList();
                var fileVolumes = kept.Select(l => l.WorkId)
                                      .Concat(move.Added.Where(a => a.WorkFileId == workFileId).Select(a => a.WorkId))
                                      .Where(volumes.ContainsKey)
                                      .Select(id => volumes[id])
                                      .ToList();
                var covered = seriesWorks.GetCoveredIds(fileVolumes);

                move.Removed.AddRange(kept.Where(l => covered.Contains(l.WorkId) && !volumes.ContainsKey(l.WorkId)));
            }
        }

        private void SwapOccupants(SeriesWorks seriesWorks, Dictionary<int, Work> volumes, EditionMove move, Dictionary<int, int> sources, HashSet<int> movingIds, HashSet<int> occupantIds, int collectionId)
        {
            var targetIds = seriesWorks.Members.Where(m => m.CollectionId == collectionId).Select(m => m.WorkId).ToHashSet();
            var sourceCollectionId = seriesWorks.GetCollections(volumes[sources.Values.First()]).First().Id;
            var involved = movingIds.Concat(occupantIds).ToHashSet();
            var occupants = new Queue<int>(occupantIds);

            while (occupants.TryDequeue(out var occupantId))
            {
                var occupant = _mediaFileService.Get(new List<int> { occupantId }).Single();
                var links = _workFileWorkRepository.GetByWorkFileId(occupant.Id);

                foreach (var link in links.Where(l => volumes.ContainsKey(l.WorkId) && targetIds.Contains(l.WorkId)))
                {
                    var destination = sources.TryGetValue(link.WorkId, out var source)
                        ? source
                        : seriesWorks.GetCounterpart(volumes[link.WorkId], sourceCollectionId)?.Id ?? throw NoMatch(occupant);

                    foreach (var outsiderId in _workFileWorkRepository.GetByWorkIds(new List<int> { destination }).Select(l => l.WorkFileId).Distinct().ToList())
                    {
                        if (involved.Add(outsiderId))
                        {
                            PullIntoEdition(seriesWorks, volumes, move, sources, outsiderId, sourceCollectionId, collectionId, involved, occupants);
                        }
                    }

                    move.Relink(link, destination, links);
                }
            }
        }

        private void PullIntoEdition(SeriesWorks seriesWorks, Dictionary<int, Work> volumes, EditionMove move, Dictionary<int, int> sources, int workFileId, int sourceCollectionId, int collectionId, HashSet<int> involved, Queue<int> occupants)
        {
            var workFile = _mediaFileService.Get(new List<int> { workFileId }).Single();
            var sourceIds = seriesWorks.Members.Where(m => m.CollectionId == sourceCollectionId).Select(m => m.WorkId).ToHashSet();
            var links = _workFileWorkRepository.GetByWorkFileId(workFileId);

            foreach (var link in links.Where(l => volumes.ContainsKey(l.WorkId) && sourceIds.Contains(l.WorkId)))
            {
                var target = seriesWorks.GetCounterpart(volumes[link.WorkId], collectionId) ?? throw NoMatch(workFile);

                move.Relink(link, target.Id, links);
                sources[target.Id] = link.WorkId;

                foreach (var holderId in _workFileWorkRepository.GetByWorkIds(new List<int> { target.Id }).Select(l => l.WorkFileId).Where(id => involved.Add(id)).ToList())
                {
                    occupants.Enqueue(holderId);
                }
            }
        }

        private EditionMove PlanReassign(int seriesId, List<ManualImportFile> files, List<ManualImportFile> refused)
        {
            var series = _seriesService.GetSeries(seriesId);
            var seriesWorks = _workService.GetSeriesWorks(seriesId);
            var volumeIds = seriesWorks.Works.Where(w => w.Kind == WorkKind.Volume).Select(w => w.Id).ToHashSet();
            var claims = new List<VolumeClaim>();

            foreach (var file in files)
            {
                if (!seriesWorks.IsValidAssignment(file.WorkIds))
                {
                    _logger.Warn("Not importing {0}: it mixes editions or a volume with its own chapters", file.Path);
                    refused.Add(file);
                    continue;
                }

                var workFileId = file.WorkFileId ?? FindTracked(series, file);

                if (workFileId.HasValue || series.Path.IsParentPath(file.Path))
                {
                    claims.Add(new VolumeClaim
                    {
                        File = file,
                        WorkFileId = workFileId,
                        VolumeIds = file.WorkIds.Where(volumeIds.Contains).ToList(),
                        Links = workFileId.HasValue ? _workFileWorkRepository.GetByWorkFileId(workFileId.Value) : new List<WorkFileWork>()
                    });
                }
            }

            claims = claims.OrderByDescending(c => c.VolumeIds.All(id => c.Links.Any(l => l.WorkId == id))).ToList();

            var occupants = _workFileWorkRepository.GetByWorkIds(claims.SelectMany(c => c.VolumeIds).Distinct().ToList());

            while (claims.FirstOrDefault(c => IsTaken(c, claims, occupants)) is { } taken)
            {
                _logger.Warn("Not importing {0}: its volume already has a file", taken.File.Path);
                refused.Add(taken.File);
                claims.Remove(taken);
            }

            var move = new EditionMove { SeriesId = seriesId, SeriesWorks = seriesWorks };

            foreach (var claim in claims.Where(c => c.WorkFileId.HasValue))
            {
                move.Removed.AddRange(claim.Links.Where(l => !claim.File.WorkIds.Contains(l.WorkId)));
                move.Added.AddRange(claim.File.WorkIds.Where(id => claim.Links.All(l => l.WorkId != id)).Select(id => new WorkFileWork { WorkFileId = claim.WorkFileId.Value, WorkId = id }));
            }

            return move;
        }

        private static bool IsTaken(VolumeClaim claim, List<VolumeClaim> claims, List<WorkFileWork> occupants)
        {
            return claim.VolumeIds.Any(id => claims.TakeWhile(c => c != claim).Any(c => c.VolumeIds.Contains(id)) ||
                                             occupants.Any(l => l.WorkId == id && l.WorkFileId != claim.WorkFileId && claims.All(c => c.WorkFileId != l.WorkFileId)));
        }

        private int? FindTracked(Series series, ManualImportFile file)
        {
            return series.Path.IsParentPath(file.Path) ? _mediaFileService.GetFilesWithRelativePath(series.Id, series.Path.GetRelativePath(file.Path)).FirstOrDefault()?.Id : null;
        }

        private static NzbDroneClientException NoMatch(WorkFile workFile)
        {
            return new NzbDroneClientException(HttpStatusCode.BadRequest, "No matching volume in the other edition for {0}", workFile.RelativePath);
        }

        private sealed class VolumeClaim
        {
            public ManualImportFile File { get; set; }
            public int? WorkFileId { get; set; }
            public List<int> VolumeIds { get; set; }
            public List<WorkFileWork> Links { get; set; }
        }

        private sealed class EditionMove
        {
            public int SeriesId { get; set; }
            public SeriesWorks SeriesWorks { get; set; }
            public List<WorkFileWork> Removed { get; } = new();
            public List<WorkFileWork> Added { get; } = new();

            public void Relink(WorkFileWork link, int workId, List<WorkFileWork> fileLinks)
            {
                Removed.Add(link);

                if (!fileLinks.Any(l => l.WorkId == workId) && !Added.Any(a => a.WorkFileId == link.WorkFileId && a.WorkId == workId))
                {
                    Added.Add(new WorkFileWork { WorkFileId = link.WorkFileId, WorkId = workId });
                }
            }
        }
    }
}
