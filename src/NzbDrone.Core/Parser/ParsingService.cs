using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Parser
{
    public interface IParsingService
    {
        Series GetSeries(string title);
        RemoteChapter Map(ParsedChapterInfo parsedChapterInfo, int bakaId, int tvRageId, string imdbId, SearchCriteriaBase searchCriteria = null);
        RemoteChapter Map(ParsedChapterInfo parsedChapterInfo, Series series);
        RemoteChapter Map(ParsedChapterInfo parsedChapterInfo, int seriesId, IEnumerable<int> chapterIds);
        List<Chapter> GetChapters(ParsedChapterInfo parsedChapterInfo, Series series, bool sceneSource, SearchCriteriaBase searchCriteria = null);
        ParsedChapterInfo ParseSpecialChapterTitle(ParsedChapterInfo parsedChapterInfo, string releaseTitle, int bakaId, int tvRageId, string imdbId, SearchCriteriaBase searchCriteria = null);
        ParsedChapterInfo ParseSpecialChapterTitle(ParsedChapterInfo parsedChapterInfo, string releaseTitle, Series series);
    }

    public class ParsingService : IParsingService
    {
        private readonly IChapterService _chapterService;
        private readonly ISeriesService _seriesService;
        private readonly IExternalLinkService _externalLinkService;
        private readonly ISceneMappingService _sceneMappingService;
        private readonly Logger _logger;

        public ParsingService(IChapterService chapterService,
                              ISeriesService seriesService,
                              IExternalLinkService externalLinkService,
                              ISceneMappingService sceneMappingService,
                              Logger logger)
        {
            _chapterService = chapterService;
            _seriesService = seriesService;
            _externalLinkService = externalLinkService;
            _sceneMappingService = sceneMappingService;
            _logger = logger;
        }

        public Series GetSeries(string title)
        {
            var parsedChapterInfo = Parser.ParseTitle(title);

            if (parsedChapterInfo == null)
            {
                return _seriesService.FindByTitle(title);
            }

            var bakaId = _sceneMappingService.FindBakaId(parsedChapterInfo.SeriesTitle, parsedChapterInfo.ReleaseTitle, parsedChapterInfo.VolumeNumber ?? -1);

            if (bakaId.HasValue)
            {
                return _seriesService.FindByBakaId(bakaId.Value);
            }

            var series = _seriesService.FindByTitle(parsedChapterInfo.SeriesTitle);

            if (series == null && parsedChapterInfo.SeriesTitleInfo.AllTitles != null)
            {
                series = GetSeriesByAllTitles(parsedChapterInfo);
            }

            if (series == null)
            {
                series = _seriesService.FindByTitle(parsedChapterInfo.SeriesTitleInfo.TitleWithoutYear,
                                                    parsedChapterInfo.SeriesTitleInfo.Year);
            }

            return series;
        }

        private Series GetSeriesByAllTitles(ParsedChapterInfo parsedChapterInfo)
        {
            var year = parsedChapterInfo.SeriesTitleInfo.Year;
            Series foundSeries = null;
            int? foundBakaId = null;

            // Match each title individually, they must all resolve to the same bakaid
            foreach (var title in parsedChapterInfo.SeriesTitleInfo.AllTitles)
            {
                Series series = null;

                if (year > 0)
                {
                    series = _seriesService.FindByTitle(title, year);

                    // Fall back to title + year being part of the title, this will allow
                    // matching series with the same name that include the year in the title.
                    if (series == null)
                    {
                        series = _seriesService.FindByTitle($"{title} {year}");
                    }
                }
                else
                {
                    series = _seriesService.FindByTitle(title);
                }

                var bakaId = series?.BakaId;

                if (series == null)
                {
                    bakaId = _sceneMappingService.FindBakaId(title, parsedChapterInfo.ReleaseTitle, parsedChapterInfo.VolumeNumber ?? -1);
                }

                if (!bakaId.HasValue)
                {
                    _logger.Trace("Title {0} not matching any series.", title);
                    continue;
                }

                if (foundBakaId.HasValue && bakaId != foundBakaId)
                {
                    _logger.Trace("Title {0} both matches bakaid {1} and {2}, no series selected.", parsedChapterInfo.SeriesTitle, foundBakaId, bakaId);
                    return null;
                }

                if (foundSeries == null)
                {
                    foundSeries = series;
                }

                foundBakaId = bakaId;
            }

            if (foundSeries == null && foundBakaId.HasValue)
            {
                foundSeries = _seriesService.FindByBakaId(foundBakaId.Value);
            }

            return foundSeries;
        }

        private Series GetSeriesAliasTitleAndYear(ParsedChapterInfo parsedChapterInfo)
        {
            var year = parsedChapterInfo.SeriesTitleInfo.Year;
            var titleWithoutyear = parsedChapterInfo.SeriesTitleInfo.TitleWithoutYear;
            var bakaId = _sceneMappingService.FindBakaId(titleWithoutyear, parsedChapterInfo.ReleaseTitle, parsedChapterInfo.VolumeNumber ?? -1);

            if (bakaId.HasValue)
            {
                var series = _seriesService.FindByBakaId(bakaId.Value);

                if (series != null && series.Year == year)
                {
                    return series;
                }
            }

            return null;
        }

        public RemoteChapter Map(ParsedChapterInfo parsedChapterInfo, int bakaId, int tvRageId, string imdbId, SearchCriteriaBase searchCriteria = null)
        {
            return Map(parsedChapterInfo, bakaId, tvRageId, imdbId, null, searchCriteria);
        }

        public RemoteChapter Map(ParsedChapterInfo parsedChapterInfo, Series series)
        {
            return Map(parsedChapterInfo, 0, 0, null, series, null);
        }

        public RemoteChapter Map(ParsedChapterInfo parsedChapterInfo, int seriesId, IEnumerable<int> chapterIds)
        {
            return new RemoteChapter
                   {
                       ParsedChapterInfo = parsedChapterInfo,
                       Series = _seriesService.GetSeries(seriesId),
                       Chapters = _chapterService.GetChapters(chapterIds)
                   };
        }

        private RemoteChapter Map(ParsedChapterInfo parsedChapterInfo, int bakaId, int tvRageId, string imdbId, Series series, SearchCriteriaBase searchCriteria)
        {
            var sceneMapping = _sceneMappingService.FindSceneMapping(parsedChapterInfo.SeriesTitle, parsedChapterInfo.ReleaseTitle, parsedChapterInfo.VolumeNumber ?? -1);

            var remoteChapter = new RemoteChapter
            {
                ParsedChapterInfo = parsedChapterInfo,
                SceneMapping = sceneMapping,
                MappedVolumeNumber = parsedChapterInfo.VolumeNumber
            };

            // Determine if the source uses scene numbering or provider numbering
            var sceneSource = true;
            if (sceneMapping != null)
            {
                if (sceneMapping.VolumeNumber.HasValue && sceneMapping.VolumeNumber.Value >= 0 &&
                    sceneMapping.SceneVolumeNumber <= parsedChapterInfo.VolumeNumber)
                {
                    remoteChapter.MappedVolumeNumber += sceneMapping.VolumeNumber.Value - sceneMapping.SceneVolumeNumber.Value;
                }

                if (parsedChapterInfo.IsVolumeTitle)
                {
                    var mappedVolumeNumber = sceneMapping.SceneVolumeNumber.NonNegative() ?? sceneMapping.VolumeNumber.NonNegative();

                    if (mappedVolumeNumber.HasValue)
                    {
                        // Assign the volume number from the mapping so we have a valid volume number
                        remoteChapter.MappedVolumeNumber = mappedVolumeNumber.Value;
                    }
                }

                // If the title type is not Scene, use the provider's numbering
                if (sceneMapping.TitleType != TitleType.Scene)
                {
                    sceneSource = false;
                }
                else if (sceneMapping.ProviderName == "XemService" &&
                         sceneMapping.SceneVolumeNumber.NonNegative().HasValue &&
                         parsedChapterInfo.VolumeNumber == 1 &&
                         sceneMapping.SceneVolumeNumber != parsedChapterInfo.VolumeNumber)
                {
                    remoteChapter.MappedVolumeNumber = sceneMapping.SceneVolumeNumber.Value;
                }
            }

            if (series == null)
            {
                var seriesMatch = FindSeries(parsedChapterInfo, bakaId, tvRageId, imdbId, sceneMapping, searchCriteria);

                if (seriesMatch != null)
                {
                    series = seriesMatch.Series;
                    remoteChapter.SeriesMatchType = seriesMatch.MatchType;
                }
            }

            if (series != null)
            {
                remoteChapter.Series = series;

                if (remoteChapter.MappedVolumeNumber.HasValue &&
                    ValidateParsedChapterInfo.ValidateForSeriesType(parsedChapterInfo, series))
                {
                    remoteChapter.Chapters = GetChapters(parsedChapterInfo, series, remoteChapter.MappedVolumeNumber.Value, sceneSource, searchCriteria);
                }
            }

            remoteChapter.Languages = parsedChapterInfo.Languages;

            if (remoteChapter.Chapters == null)
            {
                remoteChapter.Chapters = new List<Chapter>();
            }

            if (searchCriteria != null)
            {
                var requestedChapters = searchCriteria.Chapters.ToDictionaryIgnoreDuplicates(v => v.Id);
                remoteChapter.ChapterRequested = remoteChapter.Chapters.Any(v => requestedChapters.ContainsKey(v.Id));
            }

            return remoteChapter;
        }

        public List<Chapter> GetChapters(ParsedChapterInfo parsedChapterInfo, Series series, bool sceneSource, SearchCriteriaBase searchCriteria = null)
        {
            if (sceneSource)
            {
                var remoteChapter = Map(parsedChapterInfo, 0, 0, null, series, searchCriteria);

                return remoteChapter.Chapters;
            }

            if (!parsedChapterInfo.VolumeNumber.HasValue)
            {
                return new List<Chapter>();
            }

            return GetChapters(parsedChapterInfo, series, parsedChapterInfo.VolumeNumber.Value, sceneSource, searchCriteria);
        }

        private List<Chapter> GetChapters(ParsedChapterInfo parsedChapterInfo, Series series, int mappedVolumeNumber, bool sceneSource, SearchCriteriaBase searchCriteria)
        {
            if (parsedChapterInfo.FullVolume)
            {
                if (series.UseSceneNumbering && sceneSource)
                {
                    var chapters = _chapterService.GetChaptersBySceneVolume(series.Id, mappedVolumeNumber);

                    // If chapters were found by the scene volume number return them, otherwise fallback to look-up by volume number
                    if (chapters.Any())
                    {
                        return chapters;
                    }
                }

                return _chapterService.GetChaptersByVolume(series.Id, mappedVolumeNumber);
            }

            if (parsedChapterInfo.IsDaily)
            {
                var chapterInfo = GetDailyChapter(series, parsedChapterInfo.ReleaseDate, parsedChapterInfo.DailyPart, searchCriteria);

                if (chapterInfo != null)
                {
                    return new List<Chapter> { chapterInfo };
                }

                return new List<Chapter>();
            }

            if (parsedChapterInfo.IsAbsoluteNumbering)
            {
                return GetAnimeChapters(series, parsedChapterInfo, mappedVolumeNumber, sceneSource, searchCriteria);
            }

            if (parsedChapterInfo.IsPossibleSceneVolumeSpecial)
            {
                var parsedSpecialChapterInfo = ParseSpecialChapterTitle(parsedChapterInfo, parsedChapterInfo.ReleaseTitle, series);

                if (parsedSpecialChapterInfo != null)
                {
                    // Use the volume number and disable scene source since the volume/chapter numbers that were returned are not scene numbers
                    return GetStandardChapters(series, parsedSpecialChapterInfo, parsedSpecialChapterInfo.VolumeNumber.Value, false, searchCriteria);
                }
            }

            if (parsedChapterInfo.Special && mappedVolumeNumber != 0)
            {
                return new List<Chapter>();
            }

            return GetStandardChapters(series, parsedChapterInfo, mappedVolumeNumber, sceneSource, searchCriteria);
        }

        public ParsedChapterInfo ParseSpecialChapterTitle(ParsedChapterInfo parsedChapterInfo, string releaseTitle, int bakaId, int tvRageId, string imdbId, SearchCriteriaBase searchCriteria = null)
        {
            if (searchCriteria != null)
            {
                if (bakaId != 0 && bakaId == searchCriteria.Series.BakaId)
                {
                    return ParseSpecialChapterTitle(parsedChapterInfo, releaseTitle, searchCriteria.Series);
                }

                var tvRageLink = _externalLinkService.FindBySeriesIdAndName(searchCriteria.Series.Id, "TVRage");
                if (tvRageId != 0 && tvRageLink != null && tvRageLink.ExternalId == tvRageId.ToString())
                {
                    return ParseSpecialChapterTitle(parsedChapterInfo, releaseTitle, searchCriteria.Series);
                }

                var imdbLink = _externalLinkService.FindBySeriesIdAndName(searchCriteria.Series.Id, "IMDb");
                if (imdbId.IsNotNullOrWhiteSpace() && imdbLink != null && imdbLink.ExternalId == imdbId)
                {
                    return ParseSpecialChapterTitle(parsedChapterInfo, releaseTitle, searchCriteria.Series);
                }
            }

            var series = GetSeries(releaseTitle);

            if (series == null)
            {
                series = _seriesService.FindByTitleInexact(releaseTitle);
            }

            if (series == null && bakaId > 0)
            {
                series = _seriesService.FindByBakaId(bakaId);
            }

            if (series == null && tvRageId > 0)
            {
                var externalLink = _externalLinkService.FindByExternalId("TVRage", tvRageId.ToString());
                series = externalLink != null ? _seriesService.GetSeries(externalLink.SeriesId) : null;
            }

            if (series == null && imdbId.IsNotNullOrWhiteSpace())
            {
                var externalLink = _externalLinkService.FindByExternalId("IMDb", imdbId);
                series = externalLink != null ? _seriesService.GetSeries(externalLink.SeriesId) : null;
            }

            if (series == null)
            {
                _logger.Debug("No matching series {0}", releaseTitle);
                return null;
            }

            return ParseSpecialChapterTitle(parsedChapterInfo, releaseTitle, series);
        }

        public ParsedChapterInfo ParseSpecialChapterTitle(ParsedChapterInfo parsedChapterInfo, string releaseTitle, Series series)
        {
            // SxxE00 chapters are sometimes mapped via TheXEM, don't use chapter title parsing in that case.
            if (parsedChapterInfo != null && parsedChapterInfo.IsPossibleSceneVolumeSpecial && series.UseSceneNumbering)
            {
                if (_chapterService.FindChaptersBySceneNumbering(series.Id, parsedChapterInfo.VolumeNumber.Value, 0).Any())
                {
                    return parsedChapterInfo;
                }
            }

            // find special chapter in series volume 0
            var chapter = _chapterService.FindChapterByTitle(series.Id, 0, releaseTitle);

            if (chapter != null)
            {
                // create parsed info from tv chapter
                var info = new ParsedChapterInfo
                {
                    ReleaseTitle = releaseTitle,
                    SeriesTitle = series.Title,
                    SeriesTitleInfo = new SeriesTitleInfo
                        {
                            Title = series.Title
                        },
                    VolumeNumber = chapter.VolumeNumber,
                    ChapterNumbers = new int[1] { chapter.ChapterNumber },
                    FullVolume = false,
                    Quality = QualityParser.ParseQuality(releaseTitle),
                    ReleaseGroup = ReleaseGroupParser.ParseReleaseGroup(releaseTitle),
                    Languages = LanguageParser.ParseLanguages(releaseTitle),
                    Special = true
                };

                _logger.Debug("Found special chapter {0} for title '{1}'", info, releaseTitle);
                return info;
            }

            return null;
        }

        private FindSeriesResult FindSeries(ParsedChapterInfo parsedChapterInfo, int bakaId, int tvRageId, string imdbId, SceneMapping sceneMapping, SearchCriteriaBase searchCriteria)
        {
            Series series = null;

            if (sceneMapping != null)
            {
                if (searchCriteria != null && searchCriteria.Series.BakaId == sceneMapping.BakaId)
                {
                    return new FindSeriesResult(searchCriteria.Series, SeriesMatchType.Alias);
                }

                series = _seriesService.FindByBakaId(sceneMapping.BakaId);

                if (series == null)
                {
                    _logger.Debug("No matching series {0}", parsedChapterInfo.SeriesTitle);
                    return null;
                }

                return new FindSeriesResult(series, SeriesMatchType.Alias);
            }

            if (searchCriteria != null)
            {
                if (searchCriteria.Series.CleanTitle == parsedChapterInfo.SeriesTitle.CleanSeriesTitle())
                {
                    return new FindSeriesResult(searchCriteria.Series, SeriesMatchType.Title);
                }

                if (bakaId > 0 && bakaId == searchCriteria.Series.BakaId)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching series by BAKA ID {0}, an alias may be needed for: {1}", bakaId, parsedChapterInfo.SeriesTitle)
                           .Property("BakaId", bakaId)
                           .Property("ParsedChapterInfo", parsedChapterInfo)
                           .WriteSentryWarn("BakaIdMatch", bakaId.ToString(), parsedChapterInfo.SeriesTitle)
                           .Log();

                    return new FindSeriesResult(searchCriteria.Series, SeriesMatchType.Id);
                }

                var tvRageLinkCheck = _externalLinkService.FindBySeriesIdAndName(searchCriteria.Series.Id, "TVRage");
                if (tvRageId > 0 && tvRageLinkCheck != null && tvRageLinkCheck.ExternalId == tvRageId.ToString() && bakaId <= 0)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching series by TVRage ID {0}, an alias may be needed for: {1}", tvRageId, parsedChapterInfo.SeriesTitle)
                           .Property("TvRageId", tvRageId)
                           .Property("ParsedChapterInfo", parsedChapterInfo)
                           .WriteSentryWarn("TvRageIdMatch", tvRageId.ToString(), parsedChapterInfo.SeriesTitle)
                           .Log();

                    return new FindSeriesResult(searchCriteria.Series, SeriesMatchType.Id);
                }

                var imdbLinkCheck = _externalLinkService.FindBySeriesIdAndName(searchCriteria.Series.Id, "IMDb");
                if (imdbId.IsNotNullOrWhiteSpace() && imdbLinkCheck != null && imdbLinkCheck.ExternalId == imdbId && bakaId <= 0)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching series by IMDb ID {0}, an alias may be needed for: {1}", imdbId, parsedChapterInfo.SeriesTitle)
                           .Property("ImdbId", imdbId)
                           .Property("ParsedChapterInfo", parsedChapterInfo)
                           .WriteSentryWarn("ImdbIdMatch", imdbId, parsedChapterInfo.SeriesTitle)
                           .Log();

                    return new FindSeriesResult(searchCriteria.Series, SeriesMatchType.Id);
                }
            }

            var matchType = SeriesMatchType.Unknown;
            series = _seriesService.FindByTitle(parsedChapterInfo.SeriesTitle);

            if (series != null)
            {
                matchType = SeriesMatchType.Title;
            }

            if (series == null && parsedChapterInfo.SeriesTitleInfo.AllTitles != null)
            {
                series = GetSeriesByAllTitles(parsedChapterInfo);
                matchType = SeriesMatchType.Title;
            }

            if (series == null && parsedChapterInfo.SeriesTitleInfo.Year > 0)
            {
                series = _seriesService.FindByTitle(parsedChapterInfo.SeriesTitleInfo.TitleWithoutYear, parsedChapterInfo.SeriesTitleInfo.Year);
                matchType = SeriesMatchType.Title;

                if (series == null)
                {
                    series = GetSeriesAliasTitleAndYear(parsedChapterInfo);
                    matchType = SeriesMatchType.Alias;
                }
            }

            if (series == null && bakaId > 0)
            {
                series = _seriesService.FindByBakaId(bakaId);

                if (series != null)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching series by BAKA ID {0}, an alias may be needed for: {1}", bakaId, parsedChapterInfo.SeriesTitle)
                           .Property("BakaId", bakaId)
                           .Property("ParsedChapterInfo", parsedChapterInfo)
                           .WriteSentryWarn("BakaIdMatch", bakaId.ToString(), parsedChapterInfo.SeriesTitle)
                           .Log();

                    matchType = SeriesMatchType.Id;
                }
            }

            if (series == null && tvRageId > 0 && bakaId <= 0)
            {
                var externalLink = _externalLinkService.FindByExternalId("TVRage", tvRageId.ToString());
                series = externalLink != null ? _seriesService.GetSeries(externalLink.SeriesId) : null;

                if (series != null)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching series by TVRage ID {0}, an alias may be needed for: {1}", tvRageId, parsedChapterInfo.SeriesTitle)
                           .Property("TvRageId", tvRageId)
                           .Property("ParsedChapterInfo", parsedChapterInfo)
                           .WriteSentryWarn("TvRageIdMatch", tvRageId.ToString(), parsedChapterInfo.SeriesTitle)
                           .Log();

                    matchType = SeriesMatchType.Id;
                }
            }

            if (series == null && imdbId.IsNotNullOrWhiteSpace() && bakaId <= 0)
            {
                var externalLink = _externalLinkService.FindByExternalId("IMDb", imdbId);
                series = externalLink != null ? _seriesService.GetSeries(externalLink.SeriesId) : null;

                if (series != null)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching series by IMDb ID {0}, an alias may be needed for: {1}", imdbId, parsedChapterInfo.SeriesTitle)
                           .Property("ImdbId", imdbId)
                           .Property("ParsedChapterInfo", parsedChapterInfo)
                           .WriteSentryWarn("ImdbIdMatch", imdbId, parsedChapterInfo.SeriesTitle)
                           .Log();

                    matchType = SeriesMatchType.Id;
                }
            }

            if (series == null)
            {
                _logger.Debug("No matching series {0}", parsedChapterInfo.SeriesTitle);
                return null;
            }

            return new FindSeriesResult(series, matchType);
        }

        private Chapter GetDailyChapter(Series series, string releaseDate, int? part, SearchCriteriaBase searchCriteria)
        {
            Chapter chapterInfo = null;

            if (searchCriteria != null)
            {
                chapterInfo = searchCriteria.Chapters.SingleOrDefault(
                    e => e.ReleaseDate == releaseDate);
            }

            if (chapterInfo == null)
            {
                chapterInfo = _chapterService.FindChapter(series.Id, releaseDate, part);
            }

            return chapterInfo;
        }

        private List<Chapter> GetAnimeChapters(Series series, ParsedChapterInfo parsedChapterInfo, int volumeNumber, bool sceneSource, SearchCriteriaBase searchCriteria)
        {
            var result = new List<Chapter>();

            var sceneVolumeNumber = _sceneMappingService.GetSceneVolumeNumber(parsedChapterInfo.SeriesTitle, parsedChapterInfo.ReleaseTitle);

            foreach (var absoluteChapterNumber in parsedChapterInfo.AbsoluteChapterNumbers)
            {
                var chapters = new List<Chapter>();

                if (parsedChapterInfo.Special)
                {
                    var chapter = _chapterService.FindChapter(series.Id, 0, absoluteChapterNumber);
                    chapters.AddIfNotNull(chapter);
                }
                else if (sceneSource)
                {
                    // Is there a reason why we excluded volume 1 from this handling before?
                    // Might have something to do with the scene name to volume number check
                    // If this needs to be reverted tests will need to be added
                    if (sceneVolumeNumber.HasValue)
                    {
                        chapters = _chapterService.FindChaptersBySceneNumbering(series.Id, sceneVolumeNumber.Value, absoluteChapterNumber);

                        if (chapters.Empty())
                        {
                            var chapter = _chapterService.FindChapter(series.Id, sceneVolumeNumber.Value, absoluteChapterNumber);
                            chapters.AddIfNotNull(chapter);
                        }
                    }
                    else if (parsedChapterInfo.VolumeNumber > 1 && parsedChapterInfo.ChapterNumbers.Empty())
                    {
                        chapters = _chapterService.FindChaptersBySceneNumbering(series.Id, parsedChapterInfo.VolumeNumber.Value, absoluteChapterNumber);

                        if (chapters.Empty())
                        {
                            var chapter = _chapterService.FindChapter(series.Id, parsedChapterInfo.VolumeNumber.Value, absoluteChapterNumber);
                            chapters.AddIfNotNull(chapter);
                        }
                    }
                    else
                    {
                        chapters = _chapterService.FindChaptersBySceneNumbering(series.Id, absoluteChapterNumber);

                        // Don't allow multiple results without a scene name mapping.
                        if (chapters.Count > 1)
                        {
                            chapters.Clear();
                        }
                    }
                }

                if (chapters.Empty())
                {
                    var chapter = _chapterService.FindChapter(series.Id, absoluteChapterNumber);
                    chapters.AddIfNotNull(chapter);
                }

                foreach (var chapter in chapters)
                {
                    _logger.Debug("Using absolute chapter number {0} for: {1} - BAKA: {2}x{3:00}",
                                absoluteChapterNumber,
                                series.Title,
                                chapter.VolumeNumber,
                                chapter.ChapterNumber);

                    result.Add(chapter);
                }
            }

            return result;
        }

        private List<Chapter> GetStandardChapters(Series series, ParsedChapterInfo parsedChapterInfo, int mappedVolumeNumber, bool sceneSource, SearchCriteriaBase searchCriteria)
        {
            var result = new List<Chapter>();

            if (parsedChapterInfo.ChapterNumbers == null)
            {
                return new List<Chapter>();
            }

            foreach (var chapterNumber in parsedChapterInfo.ChapterNumbers)
            {
                if (series.UseSceneNumbering && sceneSource)
                {
                    var chapters = new List<Chapter>();

                    if (searchCriteria != null)
                    {
                        chapters = searchCriteria.Chapters.Where(e => e.SceneVolumeNumber == parsedChapterInfo.VolumeNumber &&
                                                                      e.SceneChapterNumber == chapterNumber).ToList();
                    }

                    if (!chapters.Any())
                    {
                        chapters = _chapterService.FindChaptersBySceneNumbering(series.Id, mappedVolumeNumber, chapterNumber);
                    }

                    if (chapters != null && chapters.Any())
                    {
                        _logger.Debug("Using Scene to BAKA Mapping for: {0} - Scene: {1}x{2:00} - BAKA: {3}",
                                    series.Title,
                                    chapters.First().SceneVolumeNumber,
                                    chapters.First().SceneChapterNumber,
                                    string.Join(", ", chapters.Select(e => string.Format("{0}x{1:00}", e.VolumeNumber, e.ChapterNumber))));

                        result.AddRange(chapters);
                        continue;
                    }
                }

                Chapter chapterInfo = null;

                if (searchCriteria != null)
                {
                    chapterInfo = searchCriteria.Chapters.SingleOrDefault(e => e.VolumeNumber == mappedVolumeNumber && e.ChapterNumber == chapterNumber);
                }

                if (chapterInfo == null)
                {
                    chapterInfo = _chapterService.FindChapter(series.Id, mappedVolumeNumber, chapterNumber);
                }

                if (chapterInfo != null)
                {
                    result.Add(chapterInfo);
                }
                else
                {
                    _logger.Debug("Unable to find {0}", parsedChapterInfo);
                }
            }

            return result;
        }
    }
}
