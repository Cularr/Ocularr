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

namespace NzbDrone.Core.MediaFiles
{
    public interface IRenameChapterFileService
    {
        List<RenameChapterFilePreview> GetRenamePreviews(int seriesId);
        List<RenameChapterFilePreview> GetRenamePreviews(int seriesId, int volumeNumber);
        List<RenameChapterFilePreview> GetRenamePreviews(List<int> seriesIds);
    }

    public class RenameChapterFileService : IRenameChapterFileService,
                                            IExecute<RenameFilesCommand>,
                                            IExecute<RenameSeriesCommand>
    {
        private readonly ISeriesService _seriesService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IMoveChapterFiles _chapterFileMover;
        private readonly IEventAggregator _eventAggregator;
        private readonly IChapterService _chapterService;
        private readonly IBuildFileNames _filenameBuilder;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public RenameChapterFileService(ISeriesService seriesService,
                                        IMediaFileService mediaFileService,
                                        IMoveChapterFiles chapterFileMover,
                                        IEventAggregator eventAggregator,
                                        IChapterService chapterService,
                                        IBuildFileNames filenameBuilder,
                                        IDiskProvider diskProvider,
                                        Logger logger)
        {
            _seriesService = seriesService;
            _mediaFileService = mediaFileService;
            _chapterFileMover = chapterFileMover;
            _eventAggregator = eventAggregator;
            _chapterService = chapterService;
            _filenameBuilder = filenameBuilder;
            _diskProvider = diskProvider;
            _logger = logger;
        }

        public List<RenameChapterFilePreview> GetRenamePreviews(int seriesId)
        {
            var series = _seriesService.GetSeries(seriesId);
            var chapters = _chapterService.GetChapterBySeries(seriesId);
            var files = _mediaFileService.GetFilesBySeries(seriesId);

            return GetPreviews(series, chapters, files)
                .OrderByDescending(e => e.VolumeNumber)
                .ThenByDescending(e => e.ChapterNumbers.First())
                .ToList();
        }

        public List<RenameChapterFilePreview> GetRenamePreviews(int seriesId, int volumeNumber)
        {
            var series = _seriesService.GetSeries(seriesId);
            var chapters = _chapterService.GetChaptersByVolume(seriesId, volumeNumber);
            var files = _mediaFileService.GetFilesByVolume(seriesId, volumeNumber);

            return GetPreviews(series, chapters, files)
                .OrderByDescending(e => e.ChapterNumbers.First()).ToList();
        }

        public List<RenameChapterFilePreview> GetRenamePreviews(List<int> seriesIds)
        {
            var seriesList = _seriesService.GetSeries(seriesIds);
            var chaptersList = _chapterService.GetChaptersBySeries(seriesIds).ToLookup(e => e.SeriesId);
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

        private IEnumerable<RenameChapterFilePreview> GetPreviews(Series series, List<Chapter> chapters, List<ChapterFile> files)
        {
            foreach (var f in files)
            {
                var file = f;
                var chaptersInFile = chapters.Where(e => e.ChapterFileId == file.Id).ToList();
                var chapterFilePath = Path.Combine(series.Path, file.RelativePath);

                if (!chaptersInFile.Any())
                {
                    _logger.Warn("File ({0}) is not linked to any chapters", chapterFilePath);
                    continue;
                }

                var volumeNumber = chaptersInFile.First().VolumeNumber;
                var newPath = _filenameBuilder.BuildFilePath(chaptersInFile, series, file, Path.GetExtension(chapterFilePath));

                if (!chapterFilePath.PathEquals(newPath, StringComparison.Ordinal))
                {
                    yield return new RenameChapterFilePreview
                    {
                        SeriesId = series.Id,
                        VolumeNumber = volumeNumber,
                        ChapterNumbers = chaptersInFile.Select(e => e.ChapterNumber).ToList(),
                        ChapterFileId = file.Id,
                        ExistingPath = file.RelativePath,
                        NewPath = series.Path.GetRelativePath(newPath)
                    };
                }
            }
        }

        private List<RenamedChapterFile> RenameFiles(List<ChapterFile> chapterFiles, Series series)
        {
            var renamed = new List<RenamedChapterFile>();

            foreach (var chapterFile in chapterFiles)
            {
                var previousRelativePath = chapterFile.RelativePath;
                var previousPath = Path.Combine(series.Path, chapterFile.RelativePath);

                try
                {
                    _logger.Debug("Renaming chapter file: {0}", chapterFile);
                    _chapterFileMover.MoveChapterFile(chapterFile, series);

                    _mediaFileService.Update(chapterFile);

                    renamed.Add(new RenamedChapterFile
                                {
                                    ChapterFile = chapterFile,
                                    PreviousRelativePath = previousRelativePath,
                                    PreviousPath = previousPath
                                });

                    _logger.Debug("Renamed chapter file: {0}", chapterFile);

                    _eventAggregator.PublishEvent(new ChapterFileRenamedEvent(series, chapterFile, previousPath));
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
            var chapterFiles = _mediaFileService.Get(message.Files);

            _logger.ProgressInfo("Renaming {0} files for {1}", chapterFiles.Count, series.Title);
            var renamedFiles = RenameFiles(chapterFiles, series);
            _logger.ProgressInfo("{0} selected chapter files renamed for {1}", renamedFiles.Count, series.Title);

            _eventAggregator.PublishEvent(new RenameCompletedEvent());
        }

        public void Execute(RenameSeriesCommand message)
        {
            _logger.Debug("Renaming all files for selected series");
            var seriesToRename = _seriesService.GetSeries(message.SeriesIds);

            foreach (var series in seriesToRename)
            {
                var chapterFiles = _mediaFileService.GetFilesBySeries(series.Id);
                _logger.ProgressInfo("Renaming all files in series: {0}", series.Title);
                var renamedFiles = RenameFiles(chapterFiles, series);
                _logger.ProgressInfo("{0} chapter files renamed for {1}", renamedFiles.Count, series.Title);
            }

            _eventAggregator.PublishEvent(new RenameCompletedEvent());
        }
    }
}
