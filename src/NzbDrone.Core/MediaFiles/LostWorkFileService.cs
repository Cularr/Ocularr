using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Files;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.Extras.Others;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles
{
    public class LostWorkFileService : IHandle<WorkInfoRefreshedEvent>
    {
        private readonly IMediaFileService _mediaFileService;
        private readonly IWorkFileWorkRepository _workFileWorkRepository;
        private readonly IWorkLinkRepository _workLinkRepository;
        private readonly IWorkService _workService;
        private readonly ISeriesService _seriesService;
        private readonly IMoveWorkFiles _workFileMover;
        private readonly IWorkFileStateService _fileStateService;
        private readonly IMetadataFileService _metadataFileService;
        private readonly IOtherExtraFileService _otherExtraFileService;
        private readonly IDiskProvider _diskProvider;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public LostWorkFileService(IMediaFileService mediaFileService,
                                   IWorkFileWorkRepository workFileWorkRepository,
                                   IWorkLinkRepository workLinkRepository,
                                   IWorkService workService,
                                   ISeriesService seriesService,
                                   IMoveWorkFiles workFileMover,
                                   IWorkFileStateService fileStateService,
                                   IMetadataFileService metadataFileService,
                                   IOtherExtraFileService otherExtraFileService,
                                   IDiskProvider diskProvider,
                                   IEventAggregator eventAggregator,
                                   Logger logger)
        {
            _mediaFileService = mediaFileService;
            _workFileWorkRepository = workFileWorkRepository;
            _workLinkRepository = workLinkRepository;
            _workService = workService;
            _seriesService = seriesService;
            _workFileMover = workFileMover;
            _fileStateService = fileStateService;
            _metadataFileService = metadataFileService;
            _otherExtraFileService = otherExtraFileService;
            _diskProvider = diskProvider;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        private Series FindTarget(Series series, WorkFile workFile, HashSet<int> removedIds, out List<int> workIds, out List<WorkFileWork> deleted)
        {
            var fileWorks = _workFileWorkRepository.GetByWorkFileId(workFile.Id);
            var lost = fileWorks.Where(w => removedIds.Contains(w.WorkId)).ToList();

            workIds = new List<int>();
            deleted = new List<WorkFileWork>();

            if (lost.Count < fileWorks.Count)
            {
                _workFileWorkRepository.DeleteMany(lost);
                return null;
            }

            var links = _workLinkRepository.GetByWorkIds(fileWorks.Select(w => w.WorkId).ToList());
            var linkedIds = links.Select(l => l.WorkId).ToHashSet();
            var ids = fileWorks.Select(w => w.WorkId).Where(linkedIds.Contains).ToList();

            workIds = ids;
            deleted = fileWorks.Where(w => !linkedIds.Contains(w.WorkId)).ToList();

            if (ids.Empty())
            {
                return null;
            }

            var candidates = links.Where(l => l.SeriesId != series.Id)
                                  .GroupBy(l => l.SeriesId)
                                  .Where(g => ids.All(id => g.Any(l => l.WorkId == id)))
                                  .Select(g => g.Key)
                                  .ToList();

            if (candidates.Empty())
            {
                return null;
            }

            return _seriesService.GetSeries(candidates)
                                 .OrderByDescending(s => s.SeriesType == SeriesType.Magazine)
                                 .ThenBy(s => s.Added)
                                 .First();
        }

        private RenamedWorkFile Move(Series series, Series target, WorkFile workFile, List<int> workIds, List<WorkFileWork> deleted)
        {
            var previousRelativePath = workFile.RelativePath;
            var previousPath = Path.Combine(series.Path, previousRelativePath);

            workFile.Path = previousPath;

            try
            {
                _workFileMover.MoveWorkFile(workFile, target);
            }
            catch (Exception e)
            {
                _logger.Warn(e, "Unable to move {0} to {1}", workFile, target);
                return null;
            }

            workFile.SeriesId = target.Id;
            workFile.VolumeNumber = _workService.GetWorks(target.Id, workIds).First().VolumeNumber;
            _mediaFileService.Update(workFile);

            if (deleted.Any())
            {
                _workFileWorkRepository.DeleteMany(deleted);
            }

            var stagingFolder = Path.Combine(target.Path, $".ocularr-move-{Guid.NewGuid():N}");

            try
            {
                MoveExtraFiles(_metadataFileService, workFile, series, target, stagingFolder);
                MoveExtraFiles(_otherExtraFileService, workFile, series, target, stagingFolder);
            }
            catch (Exception e)
            {
                _logger.Warn(e, "Unable to move extra files of {0} to {1}", workFile, target);
            }

            _logger.Info("Moved {0} from {1} to {2}, which still lists its works", workFile, series, target);

            _eventAggregator.PublishEvent(new WorkFileRenamedEvent(target, workFile, previousPath, previousRelativePath));

            return new RenamedWorkFile
            {
                WorkFile = workFile,
                PreviousRelativePath = previousRelativePath,
                PreviousPath = previousPath
            };
        }

        private void MoveExtraFiles<TExtraFile>(IExtraFileService<TExtraFile> extraFileService, WorkFile workFile, Series series, Series target, string stagingFolder)
            where TExtraFile : ExtraFile, new()
        {
            var movedFiles = new List<TExtraFile>();

            foreach (var extraFile in extraFileService.GetFilesByWorkFile(workFile.Id))
            {
                var owner = extraFile.SeriesId == series.Id ? series : _seriesService.GetSeries(extraFile.SeriesId);
                var source = Path.Combine(owner.Path, extraFile.RelativePath);
                var destination = Path.Combine(stagingFolder, extraFile.RelativePath);

                if (!_diskProvider.FileExists(source))
                {
                    continue;
                }

                try
                {
                    _diskProvider.CreateFolder(Path.GetDirectoryName(destination));
                    _diskProvider.MoveFile(source, destination);
                }
                catch (Exception e)
                {
                    _logger.Warn(e, "Unable to move extra file {0} to {1}", source, destination);
                    continue;
                }

                extraFile.SeriesId = target.Id;
                extraFile.RelativePath = target.Path.GetRelativePath(destination);
                movedFiles.Add(extraFile);
            }

            if (movedFiles.Any())
            {
                extraFileService.Upsert(movedFiles);
            }
        }

        public void Handle(WorkInfoRefreshedEvent message)
        {
            if (message.Removed.Empty())
            {
                return;
            }

            var series = message.Series;
            var removedIds = message.Removed.Select(w => w.Id).ToHashSet();
            var files = _mediaFileService.GetFilesByWorks(removedIds.ToList())
                                         .Where(f => f.SeriesId == series.Id);
            var moved = new List<WorkFileTransfer>();

            foreach (var workFile in files)
            {
                try
                {
                    var target = FindTarget(series, workFile, removedIds, out var workIds, out var deleted);
                    var renamed = target == null ? null : Move(series, target, workFile, workIds, deleted);

                    if (renamed != null)
                    {
                        moved.Add(new WorkFileTransfer(target, renamed));
                    }
                }
                catch (Exception e)
                {
                    _logger.Error(e, "Unable to move {0} of {1}", workFile, series);
                }
            }

            if (moved.Empty())
            {
                return;
            }

            _diskProvider.RemoveEmptySubfolders(series.Path);
            _fileStateService.Recalculate(series.Id);

            foreach (var group in moved.GroupBy(m => m.Target.Id))
            {
                var target = group.First().Target;

                _eventAggregator.PublishEvent(new SeriesRenamedEvent(target, group.Select(m => m.Renamed).ToList()));
                _diskProvider.RemoveEmptySubfolders(target.Path);
                _fileStateService.Recalculate(target.Id);
            }
        }
    }
}
