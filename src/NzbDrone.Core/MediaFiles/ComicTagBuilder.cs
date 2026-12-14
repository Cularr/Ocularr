using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles
{
    public class ComicTagSeries
    {
        public Series Holder { get; }
        public Series Series { get; }
        public List<string> Magazines { get; }

        public ComicTagSeries(Series holder, Series series, List<string> magazines)
        {
            Holder = holder;
            Series = series;
            Magazines = magazines;
        }
    }

    public interface IComicTagBuilder
    {
        ComicTagSeries GetTagSeries(WorkFile workFile);
        ComicTag BuildTag(WorkFile workFile, ComicTagSeries tagSeries);
    }

    public class ComicTagBuilder : IComicTagBuilder
    {
        private readonly ISeriesService _seriesService;
        private readonly ISeriesRepository _seriesRepository;
        private readonly IWorkService _workService;
        private readonly ISeriesExternalLinkService _seriesExternalLinkService;
        private readonly IComicTagTitleService _comicTagTitleService;
        private readonly IMarkdownTextConverter _markdownTextConverter;
        private readonly Logger _logger;

        public ComicTagBuilder(ISeriesService seriesService, ISeriesRepository seriesRepository, IWorkService workService, ISeriesExternalLinkService seriesExternalLinkService, IComicTagTitleService comicTagTitleService, IMarkdownTextConverter markdownTextConverter, Logger logger)
        {
            _seriesService = seriesService;
            _seriesRepository = seriesRepository;
            _workService = workService;
            _seriesExternalLinkService = seriesExternalLinkService;
            _comicTagTitleService = comicTagTitleService;
            _markdownTextConverter = markdownTextConverter;
            _logger = logger;
        }

        public ComicTagSeries GetTagSeries(WorkFile workFile)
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
            var linked = links.Empty() ? [] : _seriesRepository.FindByIds(links.Select(l => l.SeriesId).Distinct().ToList())
                                                               .OrderByOwner()
                                                               .ToList();

            var series = holder.SeriesType == SeriesType.Magazine
                ? linked.FirstOrDefault(s => s.SeriesType != SeriesType.Magazine && storyIds.Contains(s.Id)) ?? holder
                : holder;

            var magazines = linked.Where(s => s.SeriesType == SeriesType.Magazine && s.Id != series.Id)
                                  .Select(s => s.Title)
                                  .ToList();

            return new ComicTagSeries(holder, series, magazines);
        }

        public static bool HasEnded(Series series)
        {
            return series?.Status is SeriesStatusType.Completed or SeriesStatusType.Cancelled;
        }

        private static int? GetEditionCount(Work work, Series series, Lazy<SeriesWorks> seriesWorks, WorkCollection edition)
        {
            if (work == null || !HasEnded(series))
            {
                return null;
            }

            var count = edition != null ? seriesWorks.Value.CountVolumesInEdition(edition) : seriesWorks.Value.Works.Count(w => w.InEdition && w.Kind == (work.Kind == WorkKind.PartialChapter ? WorkKind.Chapter : work.Kind) && w.CountType == WorkCountType.Main);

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
            return IsoLanguages.GetTag(language);
        }

        private static string JoinDistinct(List<string> values)
        {
            var distinct = values.Where(v => v.IsNotNullOrWhiteSpace()).Distinct().ToList();
            return distinct.Count > 0 ? string.Join(",", distinct) : null;
        }

        public ComicTag BuildTag(WorkFile workFile, ComicTagSeries tagSeries)
        {
            var series = tagSeries.Series;
            var magazines = tagSeries.Magazines;

            var orderedChapters = workFile.Works?.Value?.OrderBy(c => c.Number).ToList();
            var firstChapter = orderedChapters?.FirstOrDefault();

            var creators = BuildCreatorLists(series);
            var seriesWorks = new Lazy<SeriesWorks>(() => _workService.GetSeriesWorks(series.Id));
            var languageIso = GetFileLanguage(workFile);
            var edition = orderedChapters?.Any(w => w.Kind == WorkKind.Volume) == true ? seriesWorks.Value.GetFileEdition(orderedChapters, series.SelectedCollectionId) : null;
            var foreign = edition.IsForeignCopy(GetOriginalMarkerLanguage(workFile, series) ?? languageIso);
            ParseReleaseDate(firstChapter, series, out var year, out var month, out var day);
            var titleLanguage = languageIso == null ? null : workFile.Languages?.FirstOrDefault(l => workFile.LanguageDetected && IsKnownLanguage(l) && GetLanguageIsoCode(l) == languageIso) ?? IsoLanguages.Find(languageIso)?.Language ?? Language.Unknown;
            BuildChapterNumberAndTitle(workFile, orderedChapters, firstChapter, titleLanguage, out var number, out var title);

            return new ComicTag
            {
                Series = series.Title,
                LocalizedSeries = GetLocalizedSeries(series),
                SeriesGroup = magazines.Any() ? string.Join(", ", magazines) : null,
                Number = number,
                Volume = workFile.VolumeNumber > 0 ? workFile.VolumeNumber : null,
                Title = title,
                Stories = Stories(workFile, title, _comicTagTitleService.Stories(orderedChapters ?? [], seriesWorks, titleLanguage)),
                CollectionTitle = WithPart(_comicTagTitleService.CollectionTitle(orderedChapters ?? [], titleLanguage), workFile),
                AlternativeNames = _comicTagTitleService.AlternativeNames(series),
                Summary = foreign ? null : _markdownTextConverter.ToPlainText(firstChapter?.Overview ?? series.Overview),
                Year = foreign ? null : year,
                Month = foreign ? null : month,
                Day = foreign ? null : day,
                Writer = creators.Writer,
                Penciller = creators.Penciller,
                Inker = creators.Inker,
                Colorist = creators.Colorist,
                Letterer = creators.Letterer,
                CoverArtist = creators.CoverArtist,
                Editor = creators.Editor,
                Translator = creators.Translator,
                Publisher = foreign ? null : GetPublisher(series, languageIso),
                Genre = series.Genres?.Any() == true ? string.Join(",", series.Genres) : null,
                LanguageISO = languageIso,
                PageCount = workFile.MediaInfo?.PageCount ?? 0,
                BlackAndWhite = workFile.MediaInfo?.ColorProfile == MediaInfo.ComicColorProfile.Grayscale ? "Yes" : null,
                Manga = IsRightToLeft(workFile, series) ? "YesAndRightToLeft" : null,
                AgeRating = SeriesContentRating.ToComicInfoAgeRating(series.ContentRating),
                StoryArc = workFile.MediaInfo?.StoryArc,
                Count = foreign ? null : GetEditionCount(firstChapter, series, seriesWorks, edition),
                ScanInformation = workFile.MediaInfo?.ScanInformation,
                CommunityRating = GetCommunityRating(series),
                GTIN = !foreign && orderedChapters?.Count == 1 ? firstChapter.Isbn : null,
                Links = GetLinks(series)
            };
        }

        private static decimal? GetCommunityRating(Series series)
        {
            return series.Ratings?.Votes > 0 ? Math.Round(Math.Clamp(series.Ratings.Value, 0, 10) / 2, 1, MidpointRounding.AwayFromZero) : null;
        }

        private List<string> GetLinks(Series series)
        {
            return (_seriesExternalLinkService.GetBySeriesId(series.Id) ?? [])
                .Where(l => l.RelationshipType == RelationshipType.Source && l.Url.IsNotNullOrWhiteSpace())
                .Select(l => l.Url.EscapeTagUrl())
                .Distinct()
                .ToList();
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

        private static void BuildChapterNumberAndTitle(WorkFile workFile, List<Work> orderedChapters, Work firstChapter, Language language, out string chapterNumber, out string chapterTitle)
        {
            chapterNumber = null;
            chapterTitle = null;

            var isVolumeFile = workFile.IsVolumeFile();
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

                chapterNumber = isVolumeFile ? null : (firstChapter.Number + ChapterPartValidator.GetNumberOffset(workFile))?.ToString("0.##", CultureInfo.InvariantCulture);
                var workTitle = firstChapter.TitleFor(language);
                chapterTitle = workTitle.IsNotNullOrWhiteSpace() ? workTitle : $"{kindName} {number}";

                chapterTitle = WithPart(chapterTitle, workFile);
            }
        }

        private static List<string> Stories(WorkFile workFile, string title, List<string> stories)
        {
            if (stories.Empty() && workFile.IsChapterPart && workFile.ChapterPart > 0)
            {
                return [title];
            }

            return stories.Select(s => WithPart(s, workFile)).ToList();
        }

        private static string WithPart(string title, WorkFile workFile)
        {
            if (title == null || !workFile.IsChapterPart || workFile.ChapterPart is not > 0)
            {
                return title;
            }

            return workFile.ChapterPartTotal.HasValue ? $"{title} (Part {workFile.ChapterPart} of {workFile.ChapterPartTotal})" : $"{title} (Part {workFile.ChapterPart})";
        }

        private static bool IsKnownLanguage(Language language)
        {
            return language != null && language != Language.Unknown && language != Language.Original;
        }

        private static string GetFileLanguage(WorkFile workFile)
        {
            var parsed = workFile.Languages?
                .Where(l => workFile.LanguageDetected && IsKnownLanguage(l))
                .Select(GetLanguageIsoCode)
                .FirstOrDefault(code => code != null);

            if (parsed != null)
            {
                return parsed;
            }

            var embedded = workFile.MediaInfo?.LanguageISO;

            return embedded.IsNullOrWhiteSpace() ? null : embedded;
        }

        private static string GetOriginalMarkerLanguage(WorkFile workFile, Series series)
        {
            return workFile.LanguageDetected && workFile.Languages?.Contains(Language.Original) == true && IsKnownLanguage(series.OriginalLanguage) ? GetLanguageIsoCode(series.OriginalLanguage) : null;
        }

        private static bool IsRightToLeft(WorkFile workFile, Series series)
        {
            if (workFile.MediaInfo?.IsRightToLeft == true)
            {
                return true;
            }

            return series.OriginalLanguage == Language.Japanese && workFile.MediaInfo?.IsWebtoon != true;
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
