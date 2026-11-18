using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Extras.Files;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.Extras.Others;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles
{
    public interface ISharedWorkFileTransfer
    {
        List<Series> FindHolders(Series series, List<int> workIds, ICollection<int> excludedSeriesIds = null);
        bool HoldsFile(List<Series> holders, List<int> workIds, WorkFile source = null);
        RenamedWorkFile Move(Series series, Series target, WorkFile workFile, List<int> workIds, List<WorkFileWork> deleted, string sourcePath = null);
        void Finish(Series series, List<WorkFileTransfer> moved, bool recalculateSource = true);
    }

    public class SharedWorkFileTransfer : ISharedWorkFileTransfer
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

        public SharedWorkFileTransfer(IMediaFileService mediaFileService,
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

        public List<Series> FindHolders(Series series, List<int> workIds, ICollection<int> excludedSeriesIds = null)
        {
            if (workIds.Empty())
            {
                return new List<Series>();
            }

            var candidates = _workLinkRepository.GetByWorkIds(workIds)
                                                .Where(l => l.SeriesId != series.Id && (excludedSeriesIds == null || !excludedSeriesIds.Contains(l.SeriesId)))
                                                .GroupBy(l => l.SeriesId)
                                                .Where(g => workIds.All(id => g.Any(l => l.WorkId == id)))
                                                .Select(g => g.Key)
                                                .ToList();

            if (candidates.Empty())
            {
                return new List<Series>();
            }

            return _seriesService.GetSeries(candidates)
                                 .OrderBy(s => s.SeriesType == SeriesType.Magazine)
                                 .ThenBy(s => s.Added)
                                 .ToList();
        }

        public bool HoldsFile(List<Series> holders, List<int> workIds, WorkFile source = null)
        {
            var files = _mediaFileService.GetFilesByWorks(workIds);

            return holders.Any(holder => Holds(holder, workIds, files, source));
        }

        private bool Holds(Series holder, List<int> workIds, List<WorkFile> files, WorkFile source)
        {
            bool Complete(IEnumerable<WorkFile> held, int id)
            {
                var own = held.Where(f => f.SeriesId == holder.Id && f.Works.Value.Any(w => w.Id == id)).ToList();

                if (source is { IsSplitPart: true } && workIds.Contains(id) && own.Any() && own.All(f => f.IsSplitPart))
                {
                    return own.Any(f => f.SplitPart == source.SplitPart) &&
                           SplitChapterValidator.AreFromSameSource(own.Select(f => f.ReleaseGroup)) &&
                           SplitChapterValidator.IsCompleteSplit(own.Select(f => f.SplitPart), own.Select(f => f.SplitTotal).Append(source.SplitTotal));
                }

                return SplitChapterValidator.IsCompleteSet(own);
            }

            var missing = workIds.Where(id => !Complete(files, id)).ToList();

            if (missing.Empty())
            {
                return true;
            }

            var seriesWorks = _workService.GetSeriesWorks(holder.Id);
            var works = seriesWorks.Works.Where(w => missing.Contains(w.Id)).ToList();

            if (works.Count < missing.Count)
            {
                return false;
            }

            var relatedIds = works.SelectMany(seriesWorks.GetAncestors)
                                  .Select(w => w.Id)
                                  .Concat(seriesWorks.GetCoveredIds(works))
                                  .Except(missing)
                                  .Distinct()
                                  .ToList();

            var related = relatedIds.Any() ? _mediaFileService.GetFilesByWorks(relatedIds) : new List<WorkFile>();
            var completeIds = relatedIds.Where(id => Complete(related, id)).ToHashSet();

            return works.All(w => seriesWorks.GetAncestors(w).Any(a => completeIds.Contains(a.Id)) || seriesWorks.Covers(completeIds, w));
        }

        public RenamedWorkFile Move(Series series, Series target, WorkFile workFile, List<int> workIds, List<WorkFileWork> deleted, string sourcePath = null)
        {
            var previousRelativePath = workFile.RelativePath;
            var previousPath = Path.Combine(series.Path, previousRelativePath);

            var previousSeries = workFile.Series;
            int? volumeNumber;

            try
            {
                volumeNumber = _workService.GetWorks(target.Id, workIds).First().VolumeNumber;
            }
            catch (Exception e)
            {
                _logger.Warn(e, "Unable to move {0} to {1}, it no longer lists its works", workFile, target);
                return null;
            }

            workFile.Path = sourcePath ?? previousPath;

            try
            {
                _workFileMover.MoveWorkFile(workFile, target);
            }
            catch (Exception e)
            {
                _logger.Warn(e, "Unable to move {0} to {1}", workFile, target);
                workFile.RelativePath = previousRelativePath;
                workFile.Series = previousSeries;
                return null;
            }

            workFile.SeriesId = target.Id;
            workFile.Series = target;
            workFile.VolumeNumber = volumeNumber;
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

        public void Finish(Series series, List<WorkFileTransfer> moved, bool recalculateSource = true)
        {
            if (moved.Empty())
            {
                return;
            }

            if (_diskProvider.FolderExists(series.Path))
            {
                _diskProvider.RemoveEmptySubfolders(series.Path);
            }

            if (recalculateSource)
            {
                _fileStateService.Recalculate(series.Id);
            }

            foreach (var group in moved.GroupBy(m => m.Target.Id))
            {
                var target = group.First().Target;

                _eventAggregator.PublishEvent(new SeriesRenamedEvent(target, group.Select(m => m.Renamed).ToList()));
                _diskProvider.RemoveEmptySubfolders(target.Path);
                _fileStateService.Recalculate(target.Id);
            }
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
    }
}
