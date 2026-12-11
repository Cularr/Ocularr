using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles
{
    public interface IDeleteSharedWorkFiles
    {
        void Delete(Series series, WorkFile workFile, bool deleteLinked, ICollection<int> excludedSeriesIds = null);
        void Delete(Series series, List<WorkFile> workFiles, bool deleteLinked, ICollection<int> excludedSeriesIds = null);
        void Delete(List<SeriesFileGroup> groups, bool deleteLinked, ICollection<int> excludedSeriesIds = null);
    }

    public class SharedWorkFileDeletionService : IDeleteSharedWorkFiles, IHandle<SeriesDeletedEvent>
    {
        private readonly IMediaFileService _mediaFileService;
        private readonly ISharedWorkFileTransfer _transfer;
        private readonly IDeleteMediaFiles _mediaFileDeletionService;
        private readonly ISeriesService _seriesService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IConfigService _configService;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public SharedWorkFileDeletionService(IMediaFileService mediaFileService,
                                             ISharedWorkFileTransfer transfer,
                                             IDeleteMediaFiles mediaFileDeletionService,
                                             ISeriesService seriesService,
                                             IEventAggregator eventAggregator,
                                             IConfigService configService,
                                             IWorkService workService,
                                             Logger logger)
        {
            _mediaFileService = mediaFileService;
            _transfer = transfer;
            _mediaFileDeletionService = mediaFileDeletionService;
            _seriesService = seriesService;
            _eventAggregator = eventAggregator;
            _configService = configService;
            _workService = workService;
            _logger = logger;
        }

        public void Delete(Series series, WorkFile workFile, bool deleteLinked, ICollection<int> excludedSeriesIds = null)
        {
            Delete(series, new List<WorkFile> { workFile }, deleteLinked, excludedSeriesIds);
        }

        public void Delete(Series series, List<WorkFile> workFiles, bool deleteLinked, ICollection<int> excludedSeriesIds = null)
        {
            Delete(new List<SeriesFileGroup> { new SeriesFileGroup(series, workFiles) }, deleteLinked, excludedSeriesIds);
        }

        public void Delete(List<SeriesFileGroup> groups, bool deleteLinked, ICollection<int> excludedSeriesIds = null)
        {
            if (deleteLinked)
            {
                var removed = new HashSet<int>();

                foreach (var (series, workFiles) in groups)
                {
                    foreach (var workFile in workFiles.Where(f => !removed.Contains(f.Id)))
                    {
                        var workIds = workFile.WorkIds();

                        _mediaFileDeletionService.DeleteWorkFile(series, workFile);
                        removed.Add(workFile.Id);

                        var linked = _mediaFileService.GetFilesByWorks(workIds)
                                                      .Where(f => f.SeriesId != series.Id && f.Works.Value.All(w => workIds.Contains(w.Id)) && !removed.Contains(f.Id))
                                                      .Where(f => !workFile.IsChapterPart || (f.IsChapterPart && f.ChapterPart == workFile.ChapterPart))
                                                      .DistinctBy(f => f.Id);

                        foreach (var file in linked)
                        {
                            _mediaFileDeletionService.DeleteWorkFile(_seriesService.GetSeries(file.SeriesId), file);
                            removed.Add(file.Id);
                        }
                    }
                }

                return;
            }

            var handOver = new Dictionary<int, HandOverTarget>();

            foreach (var (series, workFiles) in groups)
            {
                foreach (var (fileId, target) in _transfer.PlanHandOver(series, workFiles, excludedSeriesIds))
                {
                    handOver[fileId] = target;
                }
            }

            var handedOver = false;

            foreach (var (series, workFiles) in groups)
            {
                var moved = new List<WorkFileTransfer>();

                foreach (var workFile in workFiles)
                {
                    if (handOver.TryGetValue(workFile.Id, out var target) &&
                        _transfer.Move(series, target.Holder, workFile, target.WorkIds, new List<WorkFileWork>()) is { } renamed)
                    {
                        moved.Add(new WorkFileTransfer(target.Holder, renamed));

                        if (_configService.AutoUnmonitorPreviouslyDownloadedChapters)
                        {
                            _workService.SetMonitored(series.Id, target.WorkIds, false);
                        }

                        continue;
                    }

                    _mediaFileDeletionService.DeleteWorkFile(series, workFile);
                }

                if (moved.Any())
                {
                    _transfer.Finish(series, moved);
                    handedOver = true;
                }
            }

            if (handedOver)
            {
                _eventAggregator.PublishEvent(new DeleteCompletedEvent());
            }
        }

        public void Handle(SeriesDeletedEvent message)
        {
            var deletedIds = message.Series.Select(s => s.Id).ToHashSet();
            var handOver = new Dictionary<int, List<WorkFileHandOver>>();

            foreach (var series in message.Series)
            {
                handOver[series.Id] = new List<WorkFileHandOver>();

                foreach (var workFile in _mediaFileService.GetFilesBySeries(series.Id))
                {
                    try
                    {
                        if (_transfer.PlanHandOver(series, new[] { workFile }, deletedIds).TryGetValue(workFile.Id, out var target))
                        {
                            handOver[series.Id].Add(new WorkFileHandOver(workFile, target.WorkIds, target.Holder));
                        }
                    }
                    catch (Exception e)
                    {
                        _logger.Error(e, "Unable to hand {0} of deleted {1} to another series", workFile, series);
                    }
                }
            }

            var handedOver = false;

            foreach (var series in message.Series)
            {
                var moved = new List<WorkFileTransfer>();

                foreach (var (workFile, workIds, holder) in handOver[series.Id])
                {
                    try
                    {
                        var renamed = _transfer.Move(series, holder, workFile, workIds, new List<WorkFileWork>());

                        if (renamed != null)
                        {
                            moved.Add(new WorkFileTransfer(holder, renamed));
                        }
                    }
                    catch (Exception e)
                    {
                        _logger.Error(e, "Unable to hand {0} of deleted {1} to another series", workFile, series);
                    }
                }

                _transfer.Finish(series, moved, false);
                handedOver |= moved.Any();
            }

            if (handedOver)
            {
                _eventAggregator.PublishEvent(new DeleteCompletedEvent());
            }
        }
    }
}
