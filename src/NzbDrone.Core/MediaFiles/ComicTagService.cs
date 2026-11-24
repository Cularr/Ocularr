using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicTagService
    {
        ComicInfoModel GetChapterMetadata(WorkFile workFile);
        ComicTagWriteResult WriteTags(WorkFile workFile, bool newDownload, bool force = false);
        void SyncTags(List<Work> works);
        List<RetagWorkFilePreview> GetRetagPreviewsBySeries(int seriesId);
        List<RetagWorkFilePreview> GetRetagPreviews(int seriesId, int volumeWorkId);
        List<RetagWorkFilePreview> GetYearRetagPreviews(int seriesId, int year);
        List<RetagWorkFilePreview> GetRetagPreview(int seriesId, int workFileId);
        bool CanWriteToFile(string path);
    }

    public class ComicTagService : IComicTagService
    {
        private readonly IComicArchiveWriter _comicArchiveWriter;
        private readonly IComicArchiveMetadataReader _comicArchiveMetadataReader;
        private readonly IComicTagBuilder _comicTagBuilder;
        private readonly IComicTagMerger _comicTagMerger;
        private readonly IConfigService _configService;
        private readonly ISeriesService _seriesService;
        private readonly ISeriesRepository _seriesRepository;
        private readonly IMediaFileService _mediaFileService;
        private readonly IWorkService _workService;
        private readonly IDiskProvider _diskProvider;
        private readonly IComicFileInfoReader _comicFileInfoReader;
        private readonly ILinkedWorkFileService _linkedWorkFileService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public ComicTagService(
            IComicArchiveWriter comicArchiveWriter,
            IComicArchiveMetadataReader comicArchiveMetadataReader,
            IComicTagBuilder comicTagBuilder,
            IComicTagMerger comicTagMerger,
            IConfigService configService,
            ISeriesService seriesService,
            ISeriesRepository seriesRepository,
            IMediaFileService mediaFileService,
            IWorkService workService,
            IDiskProvider diskProvider,
            IComicFileInfoReader comicFileInfoReader,
            ILinkedWorkFileService linkedWorkFileService,
            IEventAggregator eventAggregator,
            Logger logger)
        {
            _comicArchiveWriter = comicArchiveWriter;
            _comicArchiveMetadataReader = comicArchiveMetadataReader;
            _comicTagBuilder = comicTagBuilder;
            _comicTagMerger = comicTagMerger;
            _configService = configService;
            _seriesService = seriesService;
            _seriesRepository = seriesRepository;
            _mediaFileService = mediaFileService;
            _workService = workService;
            _diskProvider = diskProvider;
            _comicFileInfoReader = comicFileInfoReader;
            _linkedWorkFileService = linkedWorkFileService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public bool CanWriteToFile(string path) => _comicArchiveWriter.CanWrite(path);

        public ComicInfoModel GetChapterMetadata(WorkFile workFile)
        {
            var tagSeries = _comicTagBuilder.GetTagSeries(workFile);

            return tagSeries == null ? null : _comicTagBuilder.BuildComicInfo(workFile, tagSeries);
        }

        public ComicTagWriteResult WriteTags(WorkFile workFile, bool newDownload, bool force = false)
        {
            if (!force)
            {
                var setting = _configService.WriteComicTags;

                if (setting == WriteComicTagsType.No ||
                    (setting == WriteComicTagsType.NewFiles && !newDownload))
                {
                    return ComicTagWriteResult.Skipped;
                }
            }

            var path = GetPath(workFile);

            try
            {
                if (!ValidateWritePath(path))
                {
                    return ComicTagWriteResult.Skipped;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.Error(ex, "Unable to inspect chapter file: {0}", path);
                return ComicTagWriteResult.Failed;
            }

            var tagSeries = _comicTagBuilder.GetTagSeries(workFile);

            if (tagSeries == null)
            {
                return ComicTagWriteResult.Skipped;
            }

            var newTags = _comicTagBuilder.BuildComicInfo(workFile, tagSeries);
            var scrub = _configService.ScrubComicTags;
            var archiveState = ReadArchiveState(path);
            var existing = archiveState.ComicInfo ?? new ComicInfoModel();
            var targetTags = scrub ? newTags : _comicTagMerger.MergeComicInfo(existing, newTags, ComicTagBuilder.HasEnded(tagSeries.Series));
            var markers = ComicMarkers.ForFile(workFile);
            _comicTagMerger.ApplyMarkers(targetTags, markers, newTags.Translator, scrub ? null : archiveState.ComicInfo, scrub ? null : archiveState.MetronInfo);
            var diff = ComicInfoDiff.Diff(existing, targetTags);
            var format = _configService.WriteComicTagsFormat;
            var writeComicInfo = format == WriteComicTagsFormat.ExistingOnly
                ? archiveState.HasComicInfo
                : format is WriteComicTagsFormat.ComicInfo or WriteComicTagsFormat.Both;
            var writeMetronInfo = format == WriteComicTagsFormat.ExistingOnly
                ? archiveState.HasMetronInfo
                : format is WriteComicTagsFormat.MetronInfo or WriteComicTagsFormat.Both;
            var targetMetronInfo = writeMetronInfo ? _comicTagMerger.BuildChangedMetronInfo(path, targetTags, tagSeries, markers, scrub, archiveState.MetronInfo, force) : null;

            writeComicInfo &= force || diff.Any();
            writeMetronInfo = targetMetronInfo != null;

            if (!writeComicInfo && !writeMetronInfo)
            {
                _logger.Debug("No tag changes for {0}", workFile);
                return ComicTagWriteResult.Unchanged;
            }

            try
            {
                _logger.Debug("Writing metadata for {0} (format: {1}, {2} changes)", path, format, diff.Count);

                var copies = _linkedWorkFileService.FindCopies(workFile);
                _comicArchiveWriter.WriteMetadata(path, writeComicInfo ? targetTags : null, writeMetronInfo ? targetMetronInfo : null);

                workFile.Size = _diskProvider.GetMediaSize(path);

                if (_configService.EnableMediaInfo)
                {
                    workFile.MediaInfo = _comicFileInfoReader.RefreshComicInfo(path, workFile.MediaInfo) ?? workFile.MediaInfo;
                }

                var relinked = new List<WorkFile>();

                if (workFile.Id > 0)
                {
                    _mediaFileService.Update(workFile);
                    relinked = copies.Where(c => _linkedWorkFileService.Relink(workFile, path, c)).ToList();
                }

                _eventAggregator.PublishEvent(new WorkFileRetaggedEvent(tagSeries.Holder, workFile, diff, scrub));
                relinked.ForEach(c => _eventAggregator.PublishEvent(new WorkFileRetaggedEvent(_seriesService.GetSeries(c.SeriesId), c, diff, scrub)));
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to write tags for chapter file: {0}", path);
                return ComicTagWriteResult.Failed;
            }

            return ComicTagWriteResult.Written;
        }

        public void SyncTags(List<Work> works)
        {
            if (_configService.WriteComicTags != WriteComicTagsType.Sync || works.Empty())
            {
                return;
            }

            var workFiles = _mediaFileService.GetFilesByWorks(works.Select(w => w.Id).ToList());
            var holders = workFiles.Select(f => f.SeriesId).Distinct().Where(id => _seriesRepository.Find(id) != null).ToHashSet();
            workFiles = workFiles.Where(f => holders.Contains(f.SeriesId)).ToList();

            _logger.Debug("Syncing comic tags for {0} files", workFiles.Count);

            foreach (var workFile in workFiles)
            {
                WriteTags(workFile, false);
            }
        }

        public List<RetagWorkFilePreview> GetRetagPreviewsBySeries(int seriesId)
        {
            return GetRetagPreviews(_mediaFileService.GetFilesBySeries(seriesId));
        }

        public List<RetagWorkFilePreview> GetRetagPreviews(int seriesId, int volumeWorkId)
        {
            return GetRetagPreviews(seriesId, _workService.GetVolumeWorks(seriesId, volumeWorkId));
        }

        public List<RetagWorkFilePreview> GetYearRetagPreviews(int seriesId, int year)
        {
            return GetRetagPreviews(seriesId, _workService.GetYearWorks(seriesId, year));
        }

        public List<RetagWorkFilePreview> GetRetagPreview(int seriesId, int workFileId)
        {
            return GetRetagPreviews(new[] { _mediaFileService.Get(workFileId) }.Where(f => f.SeriesId == seriesId));
        }

        private List<RetagWorkFilePreview> GetRetagPreviews(int seriesId, List<Work> works)
        {
            return GetRetagPreviews(_mediaFileService.GetFilesByWorks(works.Select(w => w.Id).ToList()).Where(f => f.SeriesId == seriesId));
        }

        private List<RetagWorkFilePreview> GetRetagPreviews(IEnumerable<WorkFile> files)
        {
            var previews = new List<RetagWorkFilePreview>();

            foreach (var file in files.OrderBy(x => x.VolumeNumber).ThenBy(x => x.RelativePath))
            {
                var path = GetPath(file);

                try
                {
                    if (!ValidateWritePath(path))
                    {
                        continue;
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    _logger.Warn(ex, "Unable to inspect chapter file: {0}", path);
                    continue;
                }

                var tagSeries = _comicTagBuilder.GetTagSeries(file);

                if (tagSeries == null)
                {
                    continue;
                }

                var newTags = _comicTagBuilder.BuildComicInfo(file, tagSeries);
                var archiveState = ReadArchiveState(path);
                var scrub = _configService.ScrubComicTags;
                var existing = archiveState.ComicInfo ?? new ComicInfoModel();
                var targetTags = scrub ? newTags : _comicTagMerger.MergeComicInfo(existing, newTags, ComicTagBuilder.HasEnded(tagSeries.Series));
                _comicTagMerger.ApplyMarkers(targetTags, ComicMarkers.ForFile(file), newTags.Translator, scrub ? null : archiveState.ComicInfo, scrub ? null : archiveState.MetronInfo);
                var diff = ComicInfoDiff.Diff(existing, targetTags);

                if (diff.Any())
                {
                    previews.Add(new RetagWorkFilePreview
                    {
                        SeriesId = file.SeriesId,
                        VolumeNumber = file.VolumeNumber,
                        ChapterNumbers = file.Works?.Value?.Select(c => c.Number ?? 0).ToList() ?? [],
                        WorkFileId = file.Id,
                        Path = path,
                        Changes = diff
                    });
                }
            }

            return previews;
        }

        private string GetPath(WorkFile workFile)
        {
            if (workFile.RelativePath.IsNullOrWhiteSpace())
            {
                return workFile.Path;
            }

            var series = workFile.Series?.Value ?? _seriesService.GetSeries(workFile.SeriesId);

            return Path.Combine(series.Path, workFile.RelativePath);
        }

        private bool ValidateWritePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                _logger.Warn("Chapter file has no path, cannot write tags");
                return false;
            }

            if (!_diskProvider.MediaExists(path))
            {
                _logger.Warn("Chapter file not found: {0}", path);
                return false;
            }

            if (!CanWriteToFile(path))
            {
                _logger.Debug("Cannot write to archive format: {0}", path);
                return false;
            }

            return true;
        }

        private ArchiveReadState ReadArchiveState(string path)
        {
            var state = new ArchiveReadState();

            try
            {
                state.ComicInfo = _comicArchiveMetadataReader.ExtractComicInfo(path);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to read existing ComicInfo from {0}", path);
            }

            try
            {
                state.MetronInfo = _comicArchiveMetadataReader.ExtractMetronInfo(path);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to read existing MetronInfo from {0}", path);
            }

            return state;
        }

        private class ArchiveReadState
        {
            public ComicInfoModel ComicInfo { get; set; }
            public MetronInfoModel MetronInfo { get; set; }
            public bool HasComicInfo => ComicInfo != null;
            public bool HasMetronInfo => MetronInfo != null;
        }
    }
}
