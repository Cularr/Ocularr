using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Extras.Metadata;
using NzbDrone.Core.Extras.Metadata.Consumers.ComicTags;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicTagService
    {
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
        private readonly IComicTagMapper _comicTagMapper;
        private readonly IMetadataFactory _metadataFactory;
        private readonly IComicTagPipeline _comicTagPipeline;
        private readonly IConfigService _configService;
        private readonly ISeriesService _seriesService;
        private readonly ISeriesRepository _seriesRepository;
        private readonly IMediaFileService _mediaFileService;
        private readonly IWorkService _workService;
        private readonly IWorkBindingRepository _workBindingRepository;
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
            IComicTagMapper comicTagMapper,
            IMetadataFactory metadataFactory,
            IComicTagPipeline comicTagPipeline,
            IConfigService configService,
            ISeriesService seriesService,
            ISeriesRepository seriesRepository,
            IMediaFileService mediaFileService,
            IWorkService workService,
            IWorkBindingRepository workBindingRepository,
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
            _comicTagMapper = comicTagMapper;
            _metadataFactory = metadataFactory;
            _comicTagPipeline = comicTagPipeline;
            _configService = configService;
            _seriesService = seriesService;
            _seriesRepository = seriesRepository;
            _mediaFileService = mediaFileService;
            _workService = workService;
            _workBindingRepository = workBindingRepository;
            _diskProvider = diskProvider;
            _comicFileInfoReader = comicFileInfoReader;
            _linkedWorkFileService = linkedWorkFileService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public bool CanWriteToFile(string path) => _comicArchiveWriter.CanWrite(path);

        public ComicTagWriteResult WriteTags(WorkFile workFile, bool newDownload, bool force = false)
        {
            var settings = GetSettings();

            if (settings == null || (!force && settings.WriteMode == (int)ComicTagsWriteMode.NewFiles && !newDownload))
            {
                return ComicTagWriteResult.Skipped;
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

            var prepared = Prepare(workFile, path, tagSeries, settings);
            var archiveState = prepared.ArchiveState;
            var diff = prepared.Diff;
            var writeComicInfo = prepared.WriteComicInfo;
            var writeMetronInfo = prepared.WriteMetronInfo;
            var targetMetronInfo = writeMetronInfo ? _comicTagMerger.BuildChangedMetronInfo(path, prepared.Target, tagSeries, prepared.Markers, prepared.Scrub, archiveState.MetronInfo, force) : null;
            var targetTags = _comicTagMapper.ToComicInfo(prepared.Target, prepared.Scrub ? null : archiveState.ComicInfo, settings.GetLinkSeparator());

            writeComicInfo &= force || diff.Any() || !archiveState.HasComicInfo || archiveState.ComicInfo.Web != targetTags.Web;
            writeMetronInfo = targetMetronInfo != null;

            if (!writeComicInfo && !writeMetronInfo)
            {
                _logger.Debug("No tag changes for {0}", workFile);
                return ComicTagWriteResult.Unchanged;
            }

            try
            {
                _logger.Debug("Writing metadata for {0} (ComicInfo: {1}, MetronInfo: {2}, {3} changes)", path, writeComicInfo, writeMetronInfo, diff.Count);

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

                _eventAggregator.PublishEvent(new WorkFileRetaggedEvent(tagSeries.Holder, workFile, prepared.Changes, prepared.Scrub));
                relinked.ForEach(c => _eventAggregator.PublishEvent(new WorkFileRetaggedEvent(_seriesService.GetSeries(c.SeriesId), c, prepared.Changes, prepared.Scrub)));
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
            if (GetSettings()?.WriteMode != (int)ComicTagsWriteMode.Sync || works.Empty())
            {
                return;
            }

            var workIds = works.Select(w => w.Id).ToList();
            var parentIds = _workBindingRepository.GetByChildWorkIds(workIds).Select(b => b.ParentWorkId);
            var workFiles = _mediaFileService.GetFilesByWorks(workIds.Concat(parentIds).Distinct().ToList());
            var holders = _seriesRepository.FindByIds(workFiles.Select(f => f.SeriesId).Distinct().ToList()).Select(s => s.Id).ToHashSet();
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
            var settings = GetSettings();

            if (settings == null)
            {
                return previews;
            }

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

                var prepared = Prepare(file, path, tagSeries, settings);
                var diff = prepared.Changes;

                if ((prepared.WriteComicInfo || prepared.WriteMetronInfo) && diff.Any())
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

        private ComicTagsMetadataSettings GetSettings()
        {
            return _metadataFactory.Enabled().Select(c => c.Definition.Settings).OfType<ComicTagsMetadataSettings>().FirstOrDefault();
        }

        private PreparedTags Prepare(WorkFile workFile, string path, ComicTagSeries tagSeries, ComicTagsMetadataSettings settings)
        {
            var newTags = _comicTagPipeline.Apply(tagSeries.Series, workFile, _comicTagBuilder.BuildTag(workFile, tagSeries));
            var scrub = settings.Scrub;
            var archiveState = ReadArchiveState(path);
            var fileTags = _comicTagMapper.FromComicInfo(archiveState.ComicInfo) ?? _comicTagMapper.FromMetronInfo(archiveState.MetronInfo);
            var existing = fileTags ?? new ComicTag();

            if (archiveState.MetronInfo != null)
            {
                _comicTagMapper.ReadMetronInfoFields(existing, archiveState.MetronInfo);
            }

            var target = scrub ? newTags : _comicTagMerger.MergeTag(existing, newTags, ComicTagBuilder.HasEnded(tagSeries.Series));
            var markers = ComicMarkers.ForFile(workFile);
            _comicTagMerger.ApplyMarkers(target, markers, newTags.Translator, scrub ? null : fileTags, scrub ? null : archiveState.MetronInfo);

            var writeComicInfo = settings.WriteComicInfo && (!settings.ExistingFormatsOnly || archiveState.HasComicInfo);
            var writeMetronInfo = settings.WriteMetronInfo && (!settings.ExistingFormatsOnly || archiveState.HasMetronInfo);

            var diff = ComicTagDiff.Diff(existing, target);
            var changes = writeMetronInfo
                ? diff.Where(c => writeComicInfo || c.Key != nameof(ComicTag.Title)).Concat(ComicTagDiff.DiffMetronInfo(existing, target)).ToDictionary(c => c.Key, c => c.Value)
                : diff;

            return new PreparedTags(archiveState, target, markers, scrub, writeComicInfo, writeMetronInfo, diff, changes);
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
    }
}
