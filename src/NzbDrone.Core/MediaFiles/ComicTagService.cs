using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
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

    public class ComicTagService : IComicTagService,
                                   IExecute<RetagWorkFilesCommand>,
                                   IExecute<RetagSeriesCommand>
    {
        private const int MaxConsecutiveRetagFailures = 5;

        private readonly IComicArchiveService _comicArchiveService;
        private readonly IMetronInfoMapper _metronInfoMapper;
        private readonly IMetronInfoXmlWriter _metronInfoXmlWriter;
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
            IComicArchiveService comicArchiveService,
            IMetronInfoMapper metronInfoMapper,
            IMetronInfoXmlWriter metronInfoXmlWriter,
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
            _comicArchiveService = comicArchiveService;
            _metronInfoMapper = metronInfoMapper;
            _metronInfoXmlWriter = metronInfoXmlWriter;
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

        public bool CanWriteToFile(string path) => _comicArchiveService.CanWrite(path);

        public ComicInfoModel GetChapterMetadata(WorkFile workFile)
        {
            var tagSeries = GetTagSeries(workFile);

            return tagSeries == null ? null : GetChapterMetadata(workFile, tagSeries);
        }

        private ComicInfoModel GetChapterMetadata(WorkFile workFile, TagSeries tagSeries)
        {
            var series = tagSeries.Series;
            var magazines = tagSeries.Magazines;

            var orderedChapters = workFile.Works?.Value?.OrderBy(c => c.Number).ToList();
            var firstChapter = orderedChapters?.FirstOrDefault();

            var creators = BuildCreatorLists(series);
            ParseReleaseDate(firstChapter, series, out var year, out var month, out var day);
            BuildChapterNumberAndTitle(workFile, orderedChapters, firstChapter, out var number, out var title);
            var seriesWorks = new Lazy<SeriesWorks>(() => _workService.GetSeriesWorks(series.Id));
            var languageIso = GetFileLanguage(workFile) ?? GetEditionLanguage(orderedChapters, series, seriesWorks) ?? GetLanguageIsoCode(series.OriginalLanguage);

            return new ComicInfoModel
            {
                Series = series.Title,
                LocalizedSeries = GetLocalizedSeries(series),
                SeriesGroup = magazines.Any() ? string.Join(", ", magazines) : null,
                Number = number,
                Volume = workFile.VolumeNumber > 0 ? workFile.VolumeNumber : null,
                Title = title,
                Summary = firstChapter?.Overview ?? series.Overview,
                Year = year,
                Month = month,
                Day = day,
                Writer = creators.Writer,
                Penciller = creators.Penciller,
                Inker = creators.Inker,
                Colorist = creators.Colorist,
                Letterer = creators.Letterer,
                CoverArtist = creators.CoverArtist,
                Editor = creators.Editor,
                Translator = creators.Translator,
                Publisher = GetPublisher(series, languageIso),
                Genre = series.Genres?.Any() == true ? string.Join(",", series.Genres) : null,
                LanguageISO = languageIso,
                PageCount = workFile.MediaInfo?.PageCount ?? 0,
                BlackAndWhite = workFile.MediaInfo?.ColorProfile == MediaInfo.ComicColorProfile.Grayscale ? "Yes" : null,
                Manga = IsRightToLeft(workFile, series) ? "YesAndRightToLeft" : null,
                AgeRating = SeriesContentRating.ToComicInfoAgeRating(series.ContentRating),
                StoryArc = workFile.MediaInfo?.StoryArc,
                Count = GetEditionCount(firstChapter, series, seriesWorks),
                ScanInformation = workFile.MediaInfo?.ScanInformation,
            };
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

            var tagSeries = GetTagSeries(workFile);

            if (tagSeries == null)
            {
                return ComicTagWriteResult.Skipped;
            }

            var newTags = GetChapterMetadata(workFile, tagSeries);
            var scrub = _configService.ScrubComicTags;
            var archiveState = ReadArchiveState(path);
            var existing = archiveState.ComicInfo ?? new ComicInfoModel();
            var targetTags = scrub ? newTags : MergeComicInfo(existing, newTags, HasEnded(tagSeries.Series));
            var markers = ComicMarkers.ForFile(workFile);
            ApplyMarkers(targetTags, markers, newTags.Translator, scrub ? null : archiveState.ComicInfo, scrub ? null : archiveState.MetronInfo);
            var diff = ComicInfoDiff.Diff(existing, targetTags);
            var format = _configService.WriteComicTagsFormat;
            var writeComicInfo = format == WriteComicTagsFormat.ExistingOnly
                ? archiveState.HasComicInfo
                : format is WriteComicTagsFormat.ComicInfo or WriteComicTagsFormat.Both;
            var writeMetronInfo = format == WriteComicTagsFormat.ExistingOnly
                ? archiveState.HasMetronInfo
                : format is WriteComicTagsFormat.MetronInfo or WriteComicTagsFormat.Both;
            var targetMetronInfo = writeMetronInfo ? BuildChangedMetronInfo(path, targetTags, tagSeries, markers, scrub, archiveState.MetronInfo, force) : null;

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
                _comicArchiveService.WriteMetadata(path, writeComicInfo ? targetTags : null, writeMetronInfo ? targetMetronInfo : null);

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

                var tagSeries = GetTagSeries(file);

                if (tagSeries == null)
                {
                    continue;
                }

                var newTags = GetChapterMetadata(file, tagSeries);
                var archiveState = ReadArchiveState(path);
                var scrub = _configService.ScrubComicTags;
                var existing = archiveState.ComicInfo ?? new ComicInfoModel();
                var targetTags = scrub ? newTags : MergeComicInfo(existing, newTags, HasEnded(tagSeries.Series));
                ApplyMarkers(targetTags, ComicMarkers.ForFile(file), newTags.Translator, scrub ? null : archiveState.ComicInfo, scrub ? null : archiveState.MetronInfo);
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

        public void Execute(RetagWorkFilesCommand message)
        {
            var series = _seriesService.GetSeries(message.SeriesId);
            var files = _mediaFileService.Get(message.Files);

            _logger.ProgressInfo("Re-tagging {0} files for {1}", files.Count, series.Title);

            var failed = ReportRetag(series, RetagFiles(files));

            if (failed > 0)
            {
                throw new CommandFailedException("Re-tagging failed for {0} files of {1}", failed, series.Title);
            }
        }

        public void Execute(RetagSeriesCommand message)
        {
            _logger.Debug("Re-tagging all files for selected series");

            var failed = 0;

            foreach (var seriesId in message.SeriesIds)
            {
                var series = _seriesService.GetSeries(seriesId);
                var files = _mediaFileService.GetFilesBySeries(seriesId);

                _logger.ProgressInfo("Re-tagging all files in series: {0}", series.Title);

                failed += ReportRetag(series, RetagFiles(files));
            }

            if (failed > 0)
            {
                throw new CommandFailedException("Re-tagging failed for {0} files", failed);
            }
        }

        private List<ComicTagWriteResult> RetagFiles(List<WorkFile> files)
        {
            var results = new List<ComicTagWriteResult>();
            var consecutiveFailures = 0;

            foreach (var file in files)
            {
                var result = WriteTags(file, false, force: true);
                results.Add(result);

                consecutiveFailures = result == ComicTagWriteResult.Failed ? consecutiveFailures + 1 : 0;

                if (consecutiveFailures >= MaxConsecutiveRetagFailures)
                {
                    _logger.Warn("Stopping re-tag after {0} consecutive failures", consecutiveFailures);
                    break;
                }
            }

            return results;
        }

        private int ReportRetag(Series series, List<ComicTagWriteResult> results)
        {
            var written = results.Count(r => r == ComicTagWriteResult.Written);
            var unchanged = results.Count(r => r == ComicTagWriteResult.Unchanged);
            var skipped = results.Count(r => r == ComicTagWriteResult.Skipped);
            var failed = results.Count(r => r == ComicTagWriteResult.Failed);

            _logger.ProgressInfo("Re-tagged {0} files for {1} ({2} unchanged, {3} skipped, {4} failed)", written, series.Title, unchanged, skipped, failed);

            return failed;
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
                state.ComicInfo = _comicArchiveService.ExtractComicInfo(path);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to read existing ComicInfo from {0}", path);
            }

            try
            {
                state.MetronInfo = _comicArchiveService.ExtractMetronInfo(path);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to read existing MetronInfo from {0}", path);
            }

            return state;
        }

        private MetronInfoModel BuildChangedMetronInfo(string path, ComicInfoModel targetComicInfo, TagSeries tagSeries, ComicMarkers markers, bool scrub, MetronInfoModel existingMetronInfo, bool force)
        {
            try
            {
                var existingXml = existingMetronInfo == null ? null : _metronInfoXmlWriter.Write(existingMetronInfo);
                var target = _metronInfoMapper.ConvertFromComicInfo(targetComicInfo, tagSeries.Series);

                if (target != null && !scrub && existingMetronInfo != null)
                {
                    MergeMetronInfo(existingMetronInfo, target);
                    target = existingMetronInfo;
                }

                if (target != null)
                {
                    target.Notes = markers.AddTo(target.Notes);

                    if (tagSeries.Magazines.Any())
                    {
                        target.Reprints = tagSeries.Magazines.Select(m => new MetronInfoResource { Value = m }).ToList();
                    }
                }

                return target != null && (force || _metronInfoXmlWriter.Write(target) != existingXml) ? target : null;
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to build MetronInfo.xml for {0}", path);
                return null;
            }
        }

        private static ComicInfoModel MergeComicInfo(ComicInfoModel existing, ComicInfoModel server, bool seriesEnded)
        {
            return new ComicInfoModel
            {
                Series = Merge(existing.Series, server.Series),
                Number = server.Number,
                Volume = server.Volume ?? existing.Volume,
                Title = Merge(existing.Title, server.Title),
                Summary = Merge(existing.Summary, server.Summary),
                Year = server.Year ?? existing.Year,
                Month = server.Month ?? existing.Month,
                Day = server.Day ?? existing.Day,
                Writer = Merge(existing.Writer, server.Writer),
                Penciller = Merge(existing.Penciller, server.Penciller),
                Inker = Merge(existing.Inker, server.Inker),
                Colorist = Merge(existing.Colorist, server.Colorist),
                Letterer = Merge(existing.Letterer, server.Letterer),
                CoverArtist = Merge(existing.CoverArtist, server.CoverArtist),
                Editor = Merge(existing.Editor, server.Editor),
                Translator = Merge(existing.Translator, server.Translator),
                Publisher = Merge(existing.Publisher, server.Publisher),
                Genre = Merge(existing.Genre, server.Genre),
                PageCount = server.PageCount > 0 ? server.PageCount : existing.PageCount,
                Pages = server.Pages ?? existing.Pages,
                LanguageISO = Merge(existing.LanguageISO, server.LanguageISO),
                Format = Merge(existing.Format, server.Format),
                BlackAndWhite = Merge(existing.BlackAndWhite, server.BlackAndWhite),
                Manga = Merge(existing.Manga, server.Manga),
                ScanInformation = Merge(server.ScanInformation, existing.ScanInformation),
                AgeRating = Merge(existing.AgeRating, server.AgeRating),
                StoryArc = Merge(existing.StoryArc, server.StoryArc),
                StoryArcNumber = server.StoryArcNumber ?? existing.StoryArcNumber,
                GTIN = Merge(existing.GTIN, server.GTIN),
                Web = Merge(existing.Web, server.Web),
                Notes = Merge(existing.Notes, server.Notes),
                Characters = Merge(existing.Characters, server.Characters),
                Teams = Merge(existing.Teams, server.Teams),
                Locations = Merge(existing.Locations, server.Locations),
                AlternateSeries = Merge(existing.AlternateSeries, server.AlternateSeries),
                LocalizedSeries = Merge(existing.LocalizedSeries, server.LocalizedSeries),
                AlternateNumber = server.AlternateNumber ?? existing.AlternateNumber,
                AlternateCount = server.AlternateCount ?? existing.AlternateCount,
                Count = server.Count ?? (seriesEnded ? existing.Count : null),
                Imprint = Merge(existing.Imprint, server.Imprint),
                SeriesGroup = Merge(existing.SeriesGroup, server.SeriesGroup),
                Tags = Merge(existing.Tags, server.Tags),
                MainCharacterOrTeam = Merge(existing.MainCharacterOrTeam, server.MainCharacterOrTeam),
                CommunityRating = server.CommunityRating ?? existing.CommunityRating,
                Review = Merge(existing.Review, server.Review),
                OtherElements = existing.OtherElements
            };
        }

        private static void MergeMetronInfo(MetronInfoModel existing, MetronInfoModel incoming)
        {
            if (incoming.Publisher != null)
            {
                if (existing.Publisher == null)
                {
                    existing.Publisher = incoming.Publisher;
                }
                else
                {
                    existing.Publisher.Name = Merge(existing.Publisher.Name, incoming.Publisher.Name);

                    if (incoming.Publisher.Imprint != null && incoming.Publisher.Imprint.Value.IsNotNullOrWhiteSpace())
                    {
                        existing.Publisher.Imprint = incoming.Publisher.Imprint;
                    }
                }
            }

            if (incoming.Series != null)
            {
                if (existing.Series == null)
                {
                    existing.Series = incoming.Series;
                }
                else
                {
                    existing.Series.Name = Merge(existing.Series.Name, incoming.Series.Name);
                    existing.Series.Format = Merge(existing.Series.Format, incoming.Series.Format);
                    existing.Series.Language = Merge(existing.Series.Language, incoming.Series.Language);
                    existing.Series.IssueCount = incoming.Series.IssueCount ?? existing.Series.IssueCount;
                    existing.Series.StartYear = incoming.Series.StartYear ?? existing.Series.StartYear;
                    existing.Series.EndYear = incoming.Series.EndYear ?? existing.Series.EndYear;
                    existing.Series.Status = incoming.Series.Status ?? existing.Series.Status;
                    existing.Series.Summary = Merge(existing.Series.Summary, incoming.Series.Summary);

                    if (incoming.Series.Volume.HasValue)
                    {
                        existing.Series.Volume = incoming.Series.Volume;
                    }
                }
            }

            existing.Number = incoming.Number;
            existing.MangaVolume = Merge(existing.MangaVolume, incoming.MangaVolume);
            existing.AlternativeNumber = Merge(existing.AlternativeNumber, incoming.AlternativeNumber);

            if (incoming.CommunityRating != null)
            {
                incoming.CommunityRating.RatingCount ??= existing.CommunityRating?.AverageRating == incoming.CommunityRating.AverageRating
                    ? existing.CommunityRating.RatingCount
                    : null;
                existing.CommunityRating = incoming.CommunityRating;
            }

            existing.ISBN = Merge(existing.ISBN, incoming.ISBN);
            existing.UPC = Merge(existing.UPC, incoming.UPC);
            existing.Summary = Merge(existing.Summary, incoming.Summary);
            existing.Notes = Merge(existing.Notes, incoming.Notes);

            if (incoming.CoverDate.HasValue)
            {
                existing.CoverDate = incoming.CoverDate;
            }

            if (incoming.PageCount > 0)
            {
                existing.PageCount = incoming.PageCount;
            }

            if (incoming.AgeRating != MetronAgeRating.Unknown)
            {
                existing.AgeRating = incoming.AgeRating;
            }

            MergeList(existing, incoming, m => m.Stories, (m, v) => m.Stories = v);
            MergeList(existing, incoming, m => m.Genres, (m, v) => m.Genres = v);
            MergeList(existing, incoming, m => m.Tags, (m, v) => m.Tags = v);
            MergeList(existing, incoming, m => m.Credits, (m, v) => m.Credits = v);
            MergeList(existing, incoming, m => m.Characters, (m, v) => m.Characters = v);
            MergeList(existing, incoming, m => m.Teams, (m, v) => m.Teams = v);
            MergeList(existing, incoming, m => m.Locations, (m, v) => m.Locations = v);
            MergeList(existing, incoming, m => m.Arcs, (m, v) => m.Arcs = v);
        }

        private static string Merge(string existing, string incoming) =>
            incoming.IsNotNullOrWhiteSpace() ? incoming : existing;

        private static void MergeList<TModel, TItem>(TModel existing, TModel incoming, Func<TModel, List<TItem>> getter, Action<TModel, List<TItem>> setter)
        {
            var incomingList = getter(incoming);

            if (incomingList?.Count > 0)
            {
                setter(existing, incomingList);
            }
        }

        private static CreatorFields BuildCreatorLists(Series series)
        {
            var result = new CreatorFields();

            if (series.Creators == null)
            {
                return result;
            }

            var writers = new List<string>();
            var pencillers = new List<string>();
            var inkers = new List<string>();
            var colorists = new List<string>();
            var letterers = new List<string>();
            var coverArtists = new List<string>();
            var editors = new List<string>();
            var translators = new List<string>();

            foreach (var creator in series.Creators)
            {
                if (creator.Roles == null)
                {
                    continue;
                }

                foreach (var role in creator.Roles)
                {
                    switch (role)
                    {
                        case CreatorRole.Story:
                        case CreatorRole.OriginalCreator:
                            writers.Add(creator.Name);
                            break;
                        case CreatorRole.Art:
                            pencillers.Add(creator.Name);
                            break;
                        case CreatorRole.StoryAndArt:
                            writers.Add(creator.Name);
                            pencillers.Add(creator.Name);
                            break;
                        case CreatorRole.Translator:
                            translators.Add(creator.Name);
                            break;
                        case CreatorRole.Editor:
                            editors.Add(creator.Name);
                            break;
                        case CreatorRole.Lettering:
                            letterers.Add(creator.Name);
                            break;
                        case CreatorRole.Colorist:
                            colorists.Add(creator.Name);
                            break;
                        case CreatorRole.CoverArtist:
                            coverArtists.Add(creator.Name);
                            break;
                    }
                }
            }

            result.Writer = JoinDistinct(writers);
            result.Penciller = JoinDistinct(pencillers);
            result.Inker = JoinDistinct(inkers);
            result.Colorist = JoinDistinct(colorists);
            result.Letterer = JoinDistinct(letterers);
            result.CoverArtist = JoinDistinct(coverArtists);
            result.Editor = JoinDistinct(editors);
            result.Translator = JoinDistinct(translators);

            return result;
        }

        private static void ParseReleaseDate(Work firstChapter, Series series, out int? year, out int? month, out int? day)
        {
            year = null;
            month = null;
            day = null;

            if (firstChapter?.HasPartialReleaseDate == true && firstChapter.ReleaseDateUtc.HasValue)
            {
                year = firstChapter.ReleaseDateUtc.Value.Year;
                month = firstChapter.ReleaseDate.Length == 7 ? firstChapter.ReleaseDateUtc.Value.Month : null;
            }
            else if (firstChapter?.ReleaseDate != null && DateTime.TryParse(firstChapter.ReleaseDate, out var releaseDate))
            {
                year = releaseDate.Year;
                month = releaseDate.Month;
                day = releaseDate.Day;
            }
            else if (series.Year > 0)
            {
                year = series.Year;
            }
        }

        private static void BuildChapterNumberAndTitle(WorkFile workFile, List<Work> orderedChapters, Work firstChapter, out string chapterNumber, out string chapterTitle)
        {
            chapterNumber = null;
            chapterTitle = null;

            var isVolumeFile = orderedChapters != null && orderedChapters.Count > 0 && orderedChapters.All(w => w.Kind == WorkKind.Volume);
            var kindName = isVolumeFile ? "Volume" : "Chapter";

            if (orderedChapters != null && orderedChapters.Count > 1)
            {
                var first = orderedChapters.First().Number?.ToString("0.##", CultureInfo.InvariantCulture);
                var last = orderedChapters.Last().Number?.ToString("0.##", CultureInfo.InvariantCulture);
                chapterNumber = isVolumeFile ? null : $"{first}-{last}";
                chapterTitle = $"{kindName}s {first}-{last}";
            }
            else if (firstChapter != null)
            {
                var number = firstChapter.NumberLabel ?? firstChapter.Number?.ToString("0.##", CultureInfo.InvariantCulture);

                chapterNumber = isVolumeFile ? null : (firstChapter.Number + SplitChapterValidator.GetNumberOffset(workFile))?.ToString("0.##", CultureInfo.InvariantCulture);
                chapterTitle = firstChapter.Title.IsNotNullOrWhiteSpace() ? firstChapter.Title : $"{kindName} {number}";

                if (workFile.IsSplitPart && workFile.SplitPart > 0)
                {
                    chapterTitle = workFile.SplitTotal.HasValue
                        ? $"{chapterTitle} (Part {workFile.SplitPart} of {workFile.SplitTotal})"
                        : $"{chapterTitle} (Part {workFile.SplitPart})";
                }
            }
        }

        private static string GetFileLanguage(WorkFile workFile)
        {
            var parsed = workFile.Languages?
                .Where(l => l != null && l != Language.Unknown && l != Language.Original)
                .Select(GetLanguageIsoCode)
                .FirstOrDefault(code => code != null);

            if (parsed != null)
            {
                return parsed;
            }

            var embedded = workFile.MediaInfo?.LanguageISO;

            return embedded.IsNullOrWhiteSpace() ? null : embedded;
        }

        private static string GetEditionLanguage(List<Work> works, Series series, Lazy<SeriesWorks> seriesWorks)
        {
            if (works == null || works.All(w => w.Id <= 0))
            {
                return null;
            }

            return works.SelectMany(seriesWorks.Value.GetCollections)
                .Where(c => !string.IsNullOrWhiteSpace(c.Language))
                .OrderByDescending(c => c.Id == series.SelectedCollectionId)
                .ThenBy(c => c.Id)
                .Select(c => c.Language)
                .FirstOrDefault();
        }

        private static bool IsRightToLeft(WorkFile workFile, Series series)
        {
            if (workFile.MediaInfo?.IsRightToLeft == true)
            {
                return true;
            }

            return series.OriginalLanguage == Language.Japanese && workFile.MediaInfo?.IsWebtoon != true;
        }

        private void ApplyMarkers(ComicInfoModel targetTags, ComicMarkers markers, string seriesTranslator, ComicInfoModel existing, MetronInfoModel existingMetronInfo)
        {
            if (markers.TranslationType == TranslationType.Unknown)
            {
                markers.TranslationType = TranslationParser.ParseTranslationType(existing?.ScanInformation) is var fromScan and not TranslationType.Unknown
                    ? fromScan
                    : TranslationParser.ParseTranslationType(existingMetronInfo?.Notes);
            }

            markers.ReleaseGroup = ComicMarkers.ParseReleaseGroup(existing?.ScanInformation) ??
                                   ComicMarkers.ParseReleaseGroup(existingMetronInfo?.Notes) ??
                                   markers.ReleaseGroup;

            var fileTranslator = existing?.Translator.IsNotNullOrWhiteSpace() == true
                ? existing.Translator
                : existingMetronInfo == null ? null : _metronInfoMapper.ConvertToComicInfo(existingMetronInfo)?.Translator;

            targetTags.ScanInformation = markers.AddTo(markers.ReplaceReleaseGroup(targetTags.ScanInformation));
            targetTags.Translator = fileTranslator.IsNotNullOrWhiteSpace() ? fileTranslator : markers.AddTranslator(null) ?? seriesTranslator;
        }

        private TagSeries GetTagSeries(WorkFile workFile)
        {
            var holder = workFile.Series?.Value ?? _seriesService.GetSeries(workFile.SeriesId);

            if (holder == null)
            {
                _logger.Debug("Series not found for chapter file {0}", workFile.Id);
                return null;
            }

            var workIds = workFile.Works?.Value?.Select(w => w.Id).Distinct().ToList() ?? [];
            var links = workIds.Empty() ? [] : _workService.GetWorkLinks(workIds).ToList();
            var storyIds = links.SeriesLinkedToAll(workIds);
            var linked = links.Select(l => l.SeriesId)
                              .Distinct()
                              .Select(_seriesRepository.Find)
                              .Where(s => s != null)
                              .OrderByOwner()
                              .ToList();

            var series = holder.SeriesType == SeriesType.Magazine
                ? linked.FirstOrDefault(s => s.SeriesType != SeriesType.Magazine && storyIds.Contains(s.Id)) ?? holder
                : holder;

            var magazines = linked.Where(s => s.SeriesType == SeriesType.Magazine && s.Id != series.Id)
                                  .Select(s => s.Title)
                                  .ToList();

            return new TagSeries(holder, series, magazines);
        }

        private static bool HasEnded(Series series)
        {
            return series?.Status is SeriesStatusType.Completed or SeriesStatusType.Cancelled;
        }

        private static int? GetEditionCount(Work work, Series series, Lazy<SeriesWorks> seriesWorks)
        {
            if (work == null || !HasEnded(series))
            {
                return null;
            }

            var count = seriesWorks.Value.Works.Count(w => w.InEdition && w.Kind == work.Kind && w.CountType == WorkCountType.Main);

            return count > 0 ? count : null;
        }

        private static string GetLocalizedSeries(Series series)
        {
            return new[] { series.OriginalTitle, series.MainTitle }
                .FirstOrDefault(t => t.IsNotNullOrWhiteSpace() && !t.Equals(series.Title, StringComparison.OrdinalIgnoreCase));
        }

        private static string GetPublisher(Series series, string languageIso)
        {
            if (languageIso == null)
            {
                return null;
            }

            var englishPublisher = series.GetPublisher(PublisherType.English);

            if (languageIso.EqualsIgnoreCase("en") && englishPublisher.IsNotNullOrWhiteSpace())
            {
                return englishPublisher;
            }

            return languageIso.EqualsIgnoreCase(GetLanguageIsoCode(series.OriginalLanguage)) ? series.GetPublisher(PublisherType.Original) : null;
        }

        private static string GetLanguageIsoCode(Language language)
        {
            if (language == null || language == Language.Unknown)
            {
                return null;
            }

            return IsoLanguages.Get(language)?.TwoLetterCode;
        }

        private static string JoinDistinct(List<string> values)
        {
            var distinct = values.Where(v => v.IsNotNullOrWhiteSpace()).Distinct().ToList();
            return distinct.Count > 0 ? string.Join(",", distinct) : null;
        }

        private class ArchiveReadState
        {
            public ComicInfoModel ComicInfo { get; set; }
            public MetronInfoModel MetronInfo { get; set; }
            public bool HasComicInfo => ComicInfo != null;
            public bool HasMetronInfo => MetronInfo != null;
        }

        private class CreatorFields
        {
            public string Writer { get; set; }
            public string Penciller { get; set; }
            public string Inker { get; set; }
            public string Colorist { get; set; }
            public string Letterer { get; set; }
            public string CoverArtist { get; set; }
            public string Editor { get; set; }
            public string Translator { get; set; }
        }

        private record TagSeries(Series Holder, Series Series, List<string> Magazines);
    }
}
