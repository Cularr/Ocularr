using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicTagService
    {
        ComicInfoModel GetChapterMetadata(ChapterFile chapterFile);
        void WriteTags(ChapterFile chapterFile, bool newDownload, bool force = false);
        void SyncTags(List<ChapterFile> chapterFiles);
        List<RetagChapterFilePreview> GetRetagPreviewsBySeries(int seriesId);
        bool CanWriteToFile(string path);
    }

    public class ComicTagService : IComicTagService,
                                   IExecute<RetagChapterFilesCommand>,
                                   IExecute<RetagSeriesCommand>
    {
        private readonly IComicArchiveService _comicArchiveService;
        private readonly IMetronInfoMapper _metronInfoMapper;
        private readonly IConfigService _configService;
        private readonly ISeriesService _seriesService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IDiskProvider _diskProvider;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public ComicTagService(
            IComicArchiveService comicArchiveService,
            IMetronInfoMapper metronInfoMapper,
            IConfigService configService,
            ISeriesService seriesService,
            IMediaFileService mediaFileService,
            IDiskProvider diskProvider,
            IEventAggregator eventAggregator,
            Logger logger)
        {
            _comicArchiveService = comicArchiveService;
            _metronInfoMapper = metronInfoMapper;
            _configService = configService;
            _seriesService = seriesService;
            _mediaFileService = mediaFileService;
            _diskProvider = diskProvider;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public bool CanWriteToFile(string path) => _comicArchiveService.CanWrite(path);

        public ComicInfoModel GetChapterMetadata(ChapterFile chapterFile)
        {
            var series = chapterFile.Series?.Value ?? _seriesService.GetSeries(chapterFile.SeriesId);

            if (series == null)
            {
                _logger.Debug("Series not found for chapter file {0}", chapterFile.Id);
                return null;
            }

            var orderedChapters = chapterFile.Chapters?.Value?.OrderBy(c => c.ChapterNumber).ToList();
            var firstChapter = orderedChapters?.FirstOrDefault();

            var creators = BuildCreatorLists(series);
            ParseReleaseDate(firstChapter, series, out var year, out var month, out var day);
            BuildChapterNumberAndTitle(chapterFile, orderedChapters, firstChapter, out var number, out var title, out var count);

            return new ComicInfoModel
            {
                Series = series.Title,
                Number = number,
                Volume = chapterFile.VolumeNumber > 0 ? chapterFile.VolumeNumber : null,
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
                Publisher = series.Publishers?.FirstOrDefault(),
                Genre = series.Genres?.Any() == true ? string.Join(",", series.Genres) : null,
                LanguageISO = GetLanguageIsoCode(series.OriginalLanguage) ?? chapterFile.MediaInfo?.LanguageISO,
                PageCount = chapterFile.MediaInfo?.PageCount ?? 0,
                BlackAndWhite = chapterFile.MediaInfo?.ColorProfile == MediaInfo.ComicColorProfile.Grayscale ? "Yes" : null,
                Manga = chapterFile.MediaInfo?.IsRightToLeft == true ? "YesAndRightToLeft" : null,
                AgeRating = series.ContentRating,
                StoryArc = chapterFile.MediaInfo?.StoryArc,
                Count = count,
                ScanInformation = chapterFile.MediaInfo?.ScanInformation,
            };
        }

        public void WriteTags(ChapterFile chapterFile, bool newDownload, bool force = false)
        {
            if (!force)
            {
                var setting = _configService.WriteComicTags;

                if (setting == WriteComicTagsType.No ||
                    (setting == WriteComicTagsType.NewFiles && !newDownload))
                {
                    return;
                }
            }

            var path = chapterFile.Path;

            if (!ValidateWritePath(path))
            {
                return;
            }

            var newTags = GetChapterMetadata(chapterFile);

            if (newTags == null)
            {
                return;
            }

            var scrub = _configService.ScrubComicTags;
            var archiveState = ReadArchiveState(path);
            var existing = archiveState.ComicInfo ?? new ComicInfoModel();
            var targetTags = scrub ? newTags : MergeComicInfo(existing, newTags);
            var diff = ComicInfoDiff.Diff(existing, targetTags);

            if (!diff.Any() && !force)
            {
                _logger.Debug("No tag changes for {0}", chapterFile);
                return;
            }

            try
            {
                var format = _configService.WriteComicTagsFormat;

                _logger.Debug("Writing metadata for {0} (format: {1}, {2} changes)", path, format, diff.Count);

                WriteFormats(path, format, targetTags, scrub, archiveState);

                chapterFile.Size = _diskProvider.GetFileSize(path);

                if (chapterFile.Id > 0)
                {
                    _mediaFileService.Update(chapterFile);
                }

                var series = chapterFile.Series?.Value ?? _seriesService.GetSeries(chapterFile.SeriesId);
                _eventAggregator.PublishEvent(new ChapterFileRetaggedEvent(series, chapterFile, diff, scrub));
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to write tags for chapter file: {0}", path);
            }
        }

        public void SyncTags(List<ChapterFile> chapterFiles)
        {
            if (_configService.WriteComicTags != WriteComicTagsType.Sync)
            {
                return;
            }

            _logger.Debug("Syncing comic tags for {0} files", chapterFiles.Count);

            foreach (var chapterFile in chapterFiles)
            {
                WriteTags(chapterFile, false);
            }
        }

        public List<RetagChapterFilePreview> GetRetagPreviewsBySeries(int seriesId)
        {
            var files = _mediaFileService.GetFilesBySeries(seriesId);
            var previews = new List<RetagChapterFilePreview>();

            foreach (var file in files.OrderBy(x => x.VolumeNumber).ThenBy(x => x.RelativePath))
            {
                if (!ValidateWritePath(file.Path))
                {
                    continue;
                }

                var newTags = GetChapterMetadata(file);

                if (newTags == null)
                {
                    continue;
                }

                var existing = ReadExistingComicInfo(file.Path) ?? new ComicInfoModel();
                var targetTags = _configService.ScrubComicTags ? newTags : MergeComicInfo(existing, newTags);
                var diff = ComicInfoDiff.Diff(existing, targetTags);

                if (diff.Any())
                {
                    previews.Add(new RetagChapterFilePreview
                    {
                        SeriesId = file.SeriesId,
                        VolumeNumber = file.VolumeNumber,
                        ChapterNumbers = file.Chapters?.Value?.Select(c => c.ChapterNumber).ToList() ?? [],
                        ChapterFileId = file.Id,
                        Path = file.Path,
                        Changes = diff
                    });
                }
            }

            return previews;
        }

        public void Execute(RetagChapterFilesCommand message)
        {
            var series = _seriesService.GetSeries(message.SeriesId);
            var files = _mediaFileService.Get(message.Files);

            _logger.ProgressInfo("Re-tagging {0} files for {1}", files.Count, series.Title);

            foreach (var file in files)
            {
                WriteTags(file, false, force: true);
            }

            _logger.ProgressInfo("Selected chapter files re-tagged for {0}", series.Title);
        }

        public void Execute(RetagSeriesCommand message)
        {
            _logger.Debug("Re-tagging all files for selected series");

            foreach (var seriesId in message.SeriesIds)
            {
                var series = _seriesService.GetSeries(seriesId);
                var files = _mediaFileService.GetFilesBySeries(seriesId);

                _logger.ProgressInfo("Re-tagging all files in series: {0}", series.Title);

                foreach (var file in files)
                {
                    WriteTags(file, false, force: true);
                }

                _logger.ProgressInfo("All chapter files re-tagged for {0}", series.Title);
            }
        }

        private bool ValidateWritePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                _logger.Warn("Chapter file has no path, cannot write tags");
                return false;
            }

            if (!_diskProvider.FileExists(path))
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

        private ComicInfoModel ReadExistingComicInfo(string path)
        {
            try
            {
                return _comicArchiveService.ExtractComicInfo(path);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to read existing ComicInfo from {0}", path);
                return null;
            }
        }

        private void WriteFormats(string path, WriteComicTagsFormat format, ComicInfoModel targetTags, bool scrub, ArchiveReadState archiveState)
        {
            var writeComicInfo = format is WriteComicTagsFormat.ComicInfo or WriteComicTagsFormat.Both;
            var writeMetronInfo = format is WriteComicTagsFormat.MetronInfo or WriteComicTagsFormat.Both;

            if (format == WriteComicTagsFormat.ExistingOnly)
            {
                writeComicInfo = archiveState.HasComicInfo;
                writeMetronInfo = archiveState.HasMetronInfo;
            }

            if (writeComicInfo)
            {
                _comicArchiveService.WriteComicInfo(path, targetTags);
            }

            if (writeMetronInfo)
            {
                WriteMetronInfo(path, targetTags, scrub, archiveState.MetronInfo);
            }
        }

        private void WriteMetronInfo(string path, ComicInfoModel targetComicInfo, bool scrub, MetronInfoModel existingMetronInfo)
        {
            try
            {
                var converted = _metronInfoMapper.ConvertFromComicInfo(targetComicInfo);

                if (scrub || existingMetronInfo == null)
                {
                    _comicArchiveService.WriteMetronInfo(path, converted);
                    return;
                }

                MergeMetronInfo(existingMetronInfo, converted);
                _comicArchiveService.WriteMetronInfo(path, existingMetronInfo);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to write MetronInfo.xml for {0}", path);
            }
        }

        private static ComicInfoModel MergeComicInfo(ComicInfoModel existing, ComicInfoModel server)
        {
            return new ComicInfoModel
            {
                Series = Merge(existing.Series, server.Series),
                Number = Merge(existing.Number, server.Number),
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
                LanguageISO = Merge(existing.LanguageISO, server.LanguageISO),
                Format = Merge(existing.Format, server.Format),
                BlackAndWhite = Merge(existing.BlackAndWhite, server.BlackAndWhite),
                Manga = Merge(existing.Manga, server.Manga),
                ScanInformation = Merge(existing.ScanInformation, server.ScanInformation),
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
                AlternateNumber = server.AlternateNumber ?? existing.AlternateNumber,
                AlternateCount = server.AlternateCount ?? existing.AlternateCount,
                Count = server.Count ?? existing.Count,
                Imprint = Merge(existing.Imprint, server.Imprint),
                SeriesGroup = Merge(existing.SeriesGroup, server.SeriesGroup),
                Tags = Merge(existing.Tags, server.Tags),
                MainCharacterOrTeam = Merge(existing.MainCharacterOrTeam, server.MainCharacterOrTeam),
                CommunityRating = server.CommunityRating ?? existing.CommunityRating,
                Review = Merge(existing.Review, server.Review),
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

                    if (incoming.Series.Volume.HasValue)
                    {
                        existing.Series.Volume = incoming.Series.Volume;
                    }
                }
            }

            existing.Number = Merge(existing.Number, incoming.Number);
            existing.MangaVolume = Merge(existing.MangaVolume, incoming.MangaVolume);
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

        private static void ParseReleaseDate(Chapter firstChapter, Series series, out int? year, out int? month, out int? day)
        {
            year = null;
            month = null;
            day = null;

            if (firstChapter?.ReleaseDate != null && DateTime.TryParse(firstChapter.ReleaseDate, out var releaseDate))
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

        private static void BuildChapterNumberAndTitle(ChapterFile chapterFile, List<Chapter> orderedChapters, Chapter firstChapter, out string chapterNumber, out string chapterTitle, out int? count)
        {
            chapterNumber = null;
            chapterTitle = null;
            count = null;

            if (orderedChapters != null && orderedChapters.Count > 1)
            {
                var first = orderedChapters.First().ChapterNumber;
                var last = orderedChapters.Last().ChapterNumber;
                chapterNumber = $"{first}-{last}";
                chapterTitle = $"Chapters {first}-{last}";
                count = orderedChapters.Count;
            }
            else if (firstChapter != null)
            {
                chapterNumber = firstChapter.ChapterNumber.ToString();
                chapterTitle = firstChapter.Title;

                if (chapterFile.IsSplitPart && chapterFile.SplitPart > 0)
                {
                    chapterTitle = string.IsNullOrWhiteSpace(chapterTitle)
                        ? $"Chapter {chapterNumber} (Part {chapterFile.SplitPart} of {chapterFile.SplitTotal})"
                        : $"{chapterTitle} (Part {chapterFile.SplitPart} of {chapterFile.SplitTotal})";
                }
            }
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
    }
}
