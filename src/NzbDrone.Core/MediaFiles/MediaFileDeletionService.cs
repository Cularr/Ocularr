using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles
{
    public interface IDeleteMediaFiles
    {
        void DeleteWorkFile(Series series, WorkFile workFile);
    }

    public class MediaFileDeletionService : IDeleteMediaFiles,
                                            IExecute<DeleteSeriesFilesCommand>,
                                            IHandleAsync<SeriesDeletedEvent>,
                                            IHandle<WorkFileDeletedEvent>
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IRecycleBinProvider _recycleBinProvider;
        private readonly IMediaFileService _mediaFileService;
        private readonly ISeriesService _seriesService;
        private readonly IRootFolderService _rootFolderService;
        private readonly IConfigService _configService;
        private readonly ICommandResultReporter _commandResultReporter;
        private readonly IEventAggregator _eventAggregator;
        private readonly ISharedWorkFileTransfer _transfer;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public MediaFileDeletionService(IDiskProvider diskProvider,
                                        IRecycleBinProvider recycleBinProvider,
                                        IMediaFileService mediaFileService,
                                        ISeriesService seriesService,
                                        IRootFolderService rootFolderService,
                                        IConfigService configService,
                                        ICommandResultReporter commandResultReporter,
                                        IEventAggregator eventAggregator,
                                        ISharedWorkFileTransfer transfer,
                                        IWorkService workService,
                                        Logger logger)
        {
            _diskProvider = diskProvider;
            _recycleBinProvider = recycleBinProvider;
            _mediaFileService = mediaFileService;
            _seriesService = seriesService;
            _rootFolderService = rootFolderService;
            _configService = configService;
            _commandResultReporter = commandResultReporter;
            _eventAggregator = eventAggregator;
            _transfer = transfer;
            _workService = workService;
            _logger = logger;
        }

        public void DeleteWorkFile(Series series, WorkFile workFile)
        {
            var fullPath = Path.Combine(series.Path, workFile.RelativePath);
            var rootFolder = _rootFolderService.GetBestRootFolderPath(series.Path);

            if (!_diskProvider.FolderExists(rootFolder))
            {
                _logger.Warn("Series' root folder ({0}) doesn't exist.", rootFolder);
                throw new NzbDroneClientException(HttpStatusCode.Conflict, "Series' root folder ({0}) doesn't exist.", rootFolder);
            }

            if (_diskProvider.GetDirectories(rootFolder).Empty())
            {
                _logger.Warn("Series' root folder ({0}) is empty.", rootFolder);
                throw new NzbDroneClientException(HttpStatusCode.Conflict, "Series' root folder ({0}) is empty.", rootFolder);
            }

            if (_diskProvider.FolderExists(series.Path) && _diskProvider.MediaExists(fullPath))
            {
                _logger.Info("Deleting chapter file: {0}", fullPath);

                var subfolder = _diskProvider.GetParentFolder(series.Path).GetRelativePath(_diskProvider.GetParentFolder(fullPath));

                try
                {
                    _recycleBinProvider.DeleteMedia(fullPath, subfolder);
                }
                catch (Exception e)
                {
                    _logger.Error(e, "Unable to delete chapter file");
                    throw new NzbDroneClientException(HttpStatusCode.InternalServerError, "Unable to delete chapter file");
                }
            }

            // Delete the chapter file from the database to clean it up even if the file was already deleted
            _mediaFileService.Delete(workFile, DeleteMediaFileReason.Manual);

            _eventAggregator.PublishEvent(new DeleteCompletedEvent());
        }

        public void Execute(DeleteSeriesFilesCommand message)
        {
            var handOver = new Dictionary<int, HandOverTarget>();

            foreach (var seriesId in message.SeriesIds)
            {
                try
                {
                    var series = _seriesService.GetSeries(seriesId);

                    foreach (var workFile in _mediaFileService.GetFilesBySeries(seriesId))
                    {
                        foreach (var (fileId, target) in _transfer.PlanHandOver(series, new[] { workFile }, message.SeriesIds))
                        {
                            handOver[fileId] = target;
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Unable to plan file hand-over for series with ID: {0}", seriesId);
                }
            }

            foreach (var seriesId in message.SeriesIds)
            {
                try
                {
                    var series = _seriesService.GetSeries(seriesId);
                    var mediaFiles = _mediaFileService.GetFilesBySeries(seriesId);

                    _logger.ProgressDebug("{0}: Deleting chapter files", series.Title);

                    if (mediaFiles.Count == 0)
                    {
                        _logger.Debug("No files found for series: {0}", series.Title);
                        continue;
                    }

                    var rootFolder = _rootFolderService.GetBestRootFolderPath(series.Path);

                    if (!_diskProvider.FolderExists(rootFolder))
                    {
                        _logger.Warn("Series' root folder ({0}) doesn't exist.", rootFolder);
                        _commandResultReporter.Report(CommandResult.Indeterminate);
                        continue;
                    }

                    if (_diskProvider.GetDirectories(rootFolder).Empty())
                    {
                        _logger.Warn("Series' root folder ({0}) is empty.", rootFolder);
                        _commandResultReporter.Report(CommandResult.Indeterminate);
                        continue;
                    }

                    if (!_diskProvider.FolderExists(series.Path))
                    {
                        _logger.Warn("Series' folder ({0}) does not exist.", series.Path);
                        _commandResultReporter.Report(CommandResult.Indeterminate);
                        continue;
                    }

                    var moved = new List<WorkFileTransfer>();

                    foreach (var workFile in mediaFiles)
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

                        var fullPath = Path.Combine(series.Path, workFile.RelativePath);

                        if (_diskProvider.MediaExists(fullPath))
                        {
                            _logger.Info("Deleting chapter file: {0}", fullPath);

                            var subfolder = _diskProvider.GetParentFolder(series.Path).GetRelativePath(_diskProvider.GetParentFolder(fullPath));

                            try
                            {
                                _recycleBinProvider.DeleteMedia(fullPath, subfolder);
                            }
                            catch (Exception e)
                            {
                                _logger.Error(e, "Unable to delete chapter file");
                                _commandResultReporter.Report(CommandResult.Indeterminate);
                                continue;
                            }

                            _mediaFileService.Delete(workFile, DeleteMediaFileReason.Manual);
                        }
                    }

                    _transfer.Finish(series, moved);

                    if (moved.Any())
                    {
                        _eventAggregator.PublishEvent(new DeleteCompletedEvent());
                    }

                    _logger.ProgressDebug("{0}: Deleted chapter files", series.Title);
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Unable to delete files for series with ID: {0}", seriesId);
                    _commandResultReporter.Report(CommandResult.Indeterminate);
                }
            }
        }

        public void HandleAsync(SeriesDeletedEvent message)
        {
            if (message.DeleteFiles)
            {
                var allSeries = _seriesService.GetAllSeriesPaths();

                foreach (var series in message.Series)
                {
                    foreach (var s in allSeries)
                    {
                        if (s.Key == series.Id)
                        {
                            continue;
                        }

                        if (series.Path.IsParentPath(s.Value))
                        {
                            _logger.Error("Series path: '{0}' is a parent of another series, not deleting files.", series.Path);
                            return;
                        }

                        if (series.Path.PathEquals(s.Value))
                        {
                            _logger.Error("Series path: '{0}' is the same as another series, not deleting files.", series.Path);
                            return;
                        }
                    }

                    if (_diskProvider.FolderExists(series.Path))
                    {
                        _recycleBinProvider.DeleteFolder(series.Path);
                    }

                    _eventAggregator.PublishEvent(new DeleteCompletedEvent());
                }
            }
        }

        [EventHandleOrder(EventHandleOrder.Last)]
        public void Handle(WorkFileDeletedEvent message)
        {
            if (!_configService.DeleteEmptyFolders || message.Reason == DeleteMediaFileReason.MissingFromDisk)
            {
                return;
            }

            var series = message.WorkFile.Series.Value;
            var seriesPath = series.Path;
            var folder = message.WorkFile.Path.GetParentPath();

            while (seriesPath.IsParentPath(folder))
            {
                if (_diskProvider.FolderExists(folder))
                {
                    _diskProvider.RemoveEmptySubfolders(folder);
                }

                folder = folder.GetParentPath();
            }

            _diskProvider.RemoveEmptySubfolders(seriesPath);

            if (_diskProvider.FolderEmpty(seriesPath))
            {
                _diskProvider.DeleteFolder(seriesPath, true);
            }
        }
    }
}
