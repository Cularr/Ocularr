using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles
{
    public interface IRenameWorkFileService
    {
        List<RenameWorkFilePreview> GetRenamePreviews(int seriesId);
        List<RenameWorkFilePreview> GetRenamePreviews(int seriesId, int volumeWorkId);
        List<RenameWorkFilePreview> GetYearRenamePreviews(int seriesId, int year);
        List<RenameWorkFilePreview> GetRenamePreviews(List<int> seriesIds);
    }

    public class RenameWorkFileService : IRenameWorkFileService,
                                            IExecute<RenameFilesCommand>,
                                            IExecute<RenameSeriesCommand>
    {
        private readonly ISeriesService _seriesService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IMoveWorkFiles _workFileMover;
        private readonly IEventAggregator _eventAggregator;
        private readonly IWorkService _workService;
        private readonly IBuildFileNames _filenameBuilder;
        private readonly IDiskProvider _diskProvider;
        private readonly IComicContainerInspector _comicContainerInspector;
        private readonly IWorkFileSwapRenamer _workFileSwapRenamer;
        private readonly Logger _logger;

        public RenameWorkFileService(ISeriesService seriesService,
                                        IMediaFileService mediaFileService,
                                        IMoveWorkFiles workFileMover,
                                        IEventAggregator eventAggregator,
                                        IWorkService workService,
                                        IBuildFileNames filenameBuilder,
                                        IDiskProvider diskProvider,
                                        IComicContainerInspector comicContainerInspector,
                                        IWorkFileSwapRenamer workFileSwapRenamer,
                                        Logger logger)
        {
            _seriesService = seriesService;
            _mediaFileService = mediaFileService;
            _workFileMover = workFileMover;
            _eventAggregator = eventAggregator;
            _workService = workService;
            _filenameBuilder = filenameBuilder;
            _diskProvider = diskProvider;
            _comicContainerInspector = comicContainerInspector;
            _workFileSwapRenamer = workFileSwapRenamer;
            _logger = logger;
        }

        public List<RenameWorkFilePreview> GetRenamePreviews(int seriesId)
        {
            var series = _seriesService.GetSeries(seriesId);
            var chapters = _workService.GetWorksBySeries(seriesId);
            var files = _mediaFileService.GetFilesBySeries(seriesId);

            return GetPreviews(series, chapters, files)
                .OrderByDescending(e => e.VolumeNumber)
                .ThenByDescending(e => e.ChapterNumbers.First())
                .ToList();
        }

        public List<RenameWorkFilePreview> GetRenamePreviews(int seriesId, int volumeWorkId)
        {
            var series = _seriesService.GetSeries(seriesId);
            var chapters = _workService.GetVolumeWorks(seriesId, volumeWorkId);
            var files = _mediaFileService.GetFilesByWorks(chapters.Select(c => c.Id).ToList()).Where(f => f.SeriesId == seriesId).ToList();

            return GetPreviews(series, _workService.GetWorksBySeries(seriesId), files)
                .OrderByDescending(e => e.ChapterNumbers.First()).ToList();
        }

        public List<RenameWorkFilePreview> GetYearRenamePreviews(int seriesId, int year)
        {
            var series = _seriesService.GetSeries(seriesId);
            var chapters = _workService.GetYearWorks(seriesId, year);
            var files = _mediaFileService.GetFilesByWorks(chapters.Select(c => c.Id).ToList()).Where(f => f.SeriesId == seriesId).ToList();

            return GetPreviews(series, chapters, files)
                .OrderByDescending(e => e.ChapterNumbers.First()).ToList();
        }

        public List<RenameWorkFilePreview> GetRenamePreviews(List<int> seriesIds)
        {
            var seriesList = _seriesService.GetSeries(seriesIds);
            var chaptersList = _workService.GetWorksBySeries(seriesIds).ToLookup(e => e.SeriesId);
            var filesList = _mediaFileService.GetFilesBySeriesIds(seriesIds).ToLookup(f => f.SeriesId);

            return seriesList.SelectMany(series =>
                {
                    var chapters = chaptersList[series.Id].ToList();
                    var files = filesList[series.Id].ToList();

                    return GetPreviews(series, chapters, files);
                })
                .OrderByDescending(e => e.SeriesId)
                .ThenByDescending(e => e.VolumeNumber)
                .ThenByDescending(e => e.ChapterNumbers.First())
                .ToList();
        }

        private IEnumerable<RenameWorkFilePreview> GetPreviews(Series series, List<Work> chapters, List<WorkFile> files)
        {
            foreach (var f in files)
            {
                var file = f;
                var workIdsInFile = file.Works.Value.Select(w => w.Id).ToHashSet();
                var chaptersInFile = chapters.Where(e => workIdsInFile.Contains(e.Id)).ToList();
                var workFilePath = Path.Combine(series.Path, file.RelativePath);

                if (!chaptersInFile.Any())
                {
                    _logger.Warn("File ({0}) is not linked to any chapters", workFilePath);
                    continue;
                }

                var volumeNumber = chaptersInFile.First().VolumeNumber;
                var newPath = _filenameBuilder.BuildFilePath(chaptersInFile, series, file, _comicContainerInspector.GetExtension(workFilePath));

                if (!workFilePath.PathEquals(newPath, StringComparison.Ordinal))
                {
                    yield return new RenameWorkFilePreview
                    {
                        SeriesId = series.Id,
                        VolumeNumber = volumeNumber,
                        ChapterNumbers = chaptersInFile.Select(e => e.Number ?? 0).ToList(),
                        WorkFileId = file.Id,
                        ExistingPath = file.RelativePath,
                        NewPath = series.Path.GetRelativePath(newPath)
                    };
                }
            }
        }

        private List<RenamedWorkFile> RenameFiles(List<WorkFile> workFiles, Series series)
        {
            var renamed = _workFileSwapRenamer.RenameSwapped(workFiles, series);

            foreach (var workFile in workFiles.Where(f => renamed.All(r => r.WorkFile != f)))
            {
                var previousRelativePath = workFile.RelativePath;
                var previousPath = Path.Combine(series.Path, workFile.RelativePath);

                try
                {
                    _logger.Debug("Renaming chapter file: {0}", workFile);
                    _workFileMover.MoveWorkFile(workFile, series);

                    _mediaFileService.Update(workFile);

                    renamed.Add(new RenamedWorkFile
                                {
                                    WorkFile = workFile,
                                    PreviousRelativePath = previousRelativePath,
                                    PreviousPath = previousPath
                                });

                    _logger.Debug("Renamed chapter file: {0}", workFile);

                    _eventAggregator.PublishEvent(new WorkFileRenamedEvent(series, workFile, previousPath));
                }
                catch (FileAlreadyExistsException ex)
                {
                    _logger.Warn("File not renamed, there is already a file at the destination: {0}", ex.Filename);
                }
                catch (SameFilenameException ex)
                {
                    _logger.Debug("File not renamed, source and destination are the same: {0}", ex.Filename);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Failed to rename file {0}", previousPath);
                }
            }

            if (renamed.Any())
            {
                _diskProvider.RemoveEmptySubfolders(series.Path);

                _eventAggregator.PublishEvent(new SeriesRenamedEvent(series, renamed));
            }

            return renamed;
        }

        public void Execute(RenameFilesCommand message)
        {
            var series = _seriesService.GetSeries(message.SeriesId);
            var workFiles = _mediaFileService.Get(message.Files);

            _logger.ProgressInfo("Renaming {0} files for {1}", workFiles.Count, series.Title);
            var renamedFiles = RenameFiles(workFiles, series);
            _logger.ProgressInfo("{0} selected chapter files renamed for {1}", renamedFiles.Count, series.Title);

            _eventAggregator.PublishEvent(new RenameCompletedEvent());
        }

        public void Execute(RenameSeriesCommand message)
        {
            _logger.Debug("Renaming all files for selected series");
            var seriesToRename = _seriesService.GetSeries(message.SeriesIds);

            foreach (var series in seriesToRename)
            {
                var workFiles = _mediaFileService.GetFilesBySeries(series.Id);
                _logger.ProgressInfo("Renaming all files in series: {0}", series.Title);
                var renamedFiles = RenameFiles(workFiles, series);
                _logger.ProgressInfo("{0} chapter files renamed for {1}", renamedFiles.Count, series.Title);
            }

            _eventAggregator.PublishEvent(new RenameCompletedEvent());
        }
    }
}
