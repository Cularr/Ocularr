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
        RemoteWork Map(ParsedWorkInfo parsedWorkInfo, int bakaId, SearchCriteriaBase searchCriteria = null, Dictionary<string, string> externalIds = null);
        RemoteWork Map(ParsedWorkInfo parsedWorkInfo, Series series);
        RemoteWork Map(ParsedWorkInfo parsedWorkInfo, int seriesId, IEnumerable<int> chapterIds);
        List<Chapter> GetChapters(ParsedWorkInfo parsedWorkInfo, Series series, bool sceneSource, SearchCriteriaBase searchCriteria = null);
        ParsedWorkInfo ParseSpecialChapterTitle(ParsedWorkInfo parsedWorkInfo, string releaseTitle, int bakaId, SearchCriteriaBase searchCriteria = null, Dictionary<string, string> externalIds = null);
        ParsedWorkInfo ParseSpecialChapterTitle(ParsedWorkInfo parsedWorkInfo, string releaseTitle, Series series);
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
            var parsedWorkInfo = Parser.ParseTitle(title);

            if (parsedWorkInfo == null)
            {
                return _seriesService.FindByTitle(title);
            }

            var bakaId = _sceneMappingService.FindBakaId(parsedWorkInfo.SeriesTitle, parsedWorkInfo.ReleaseTitle, parsedWorkInfo.VolumeNumber ?? -1);

            if (bakaId.HasValue)
            {
                return _seriesService.FindByBakaId(bakaId.Value);
            }

            var series = _seriesService.FindByTitle(parsedWorkInfo.SeriesTitle);

            if (series == null && parsedWorkInfo.SeriesTitleInfo.AllTitles != null)
            {
                series = GetSeriesByAllTitles(parsedWorkInfo);
            }

            if (series == null)
            {
                series = _seriesService.FindByTitle(parsedWorkInfo.SeriesTitleInfo.TitleWithoutYear,
                                                    parsedWorkInfo.SeriesTitleInfo.Year);
            }

            return series;
        }

        private Series GetSeriesByAllTitles(ParsedWorkInfo parsedWorkInfo)
        {
            var year = parsedWorkInfo.SeriesTitleInfo.Year;
            Series foundSeries = null;
            int? foundBakaId = null;

            // Match each title individually, they must all resolve to the same bakaid
            foreach (var title in parsedWorkInfo.SeriesTitleInfo.AllTitles)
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
                    bakaId = _sceneMappingService.FindBakaId(title, parsedWorkInfo.ReleaseTitle, parsedWorkInfo.VolumeNumber ?? -1);
                }

                if (!bakaId.HasValue)
                {
                    _logger.Trace("Title {0} not matching any series.", title);
                    continue;
                }

                if (foundBakaId.HasValue && bakaId != foundBakaId)
                {
                    _logger.Trace("Title {0} both matches bakaid {1} and {2}, no series selected.", parsedWorkInfo.SeriesTitle, foundBakaId, bakaId);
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

        private Series GetSeriesAliasTitleAndYear(ParsedWorkInfo parsedWorkInfo)
        {
            var year = parsedWorkInfo.SeriesTitleInfo.Year;
            var titleWithoutyear = parsedWorkInfo.SeriesTitleInfo.TitleWithoutYear;
            var bakaId = _sceneMappingService.FindBakaId(titleWithoutyear, parsedWorkInfo.ReleaseTitle, parsedWorkInfo.VolumeNumber ?? -1);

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

        public RemoteWork Map(ParsedWorkInfo parsedWorkInfo, int bakaId, SearchCriteriaBase searchCriteria = null, Dictionary<string, string> externalIds = null)
        {
            return Map(parsedWorkInfo, bakaId, null, searchCriteria, externalIds);
        }

        public RemoteWork Map(ParsedWorkInfo parsedWorkInfo, Series series)
        {
            return Map(parsedWorkInfo, 0, series, null);
        }

        public RemoteWork Map(ParsedWorkInfo parsedWorkInfo, int seriesId, IEnumerable<int> chapterIds)
        {
            return new RemoteWork
                   {
                       ParsedWorkInfo = parsedWorkInfo,
                       Series = _seriesService.GetSeries(seriesId),
                       Chapters = _chapterService.GetChapters(chapterIds)
                   };
        }

        private RemoteWork Map(ParsedWorkInfo parsedWorkInfo, int bakaId, Series series, SearchCriteriaBase searchCriteria, Dictionary<string, string> externalIds = null)
        {
            var sceneMapping = _sceneMappingService.FindSceneMapping(parsedWorkInfo.SeriesTitle, parsedWorkInfo.ReleaseTitle, parsedWorkInfo.VolumeNumber ?? -1);

            var remoteWork = new RemoteWork
            {
                ParsedWorkInfo = parsedWorkInfo,
                SceneMapping = sceneMapping,
                MappedVolumeNumber = parsedWorkInfo.VolumeNumber
            };

            // Determine if the source uses scene numbering or provider numbering
            var sceneSource = true;
            if (sceneMapping != null)
            {
                if (sceneMapping.VolumeNumber.HasValue && sceneMapping.VolumeNumber.Value >= 0 &&
                    sceneMapping.SceneVolumeNumber <= parsedWorkInfo.VolumeNumber)
                {
                    remoteWork.MappedVolumeNumber += sceneMapping.VolumeNumber.Value - sceneMapping.SceneVolumeNumber.Value;
                }

                if (parsedWorkInfo.IsVolumeTitle)
                {
                    var mappedVolumeNumber = sceneMapping.SceneVolumeNumber.NonNegative() ?? sceneMapping.VolumeNumber.NonNegative();

                    if (mappedVolumeNumber.HasValue)
                    {
                        // Assign the volume number from the mapping so we have a valid volume number
                        remoteWork.MappedVolumeNumber = mappedVolumeNumber.Value;
                    }
                }

                // If the title type is not Scene, use the provider's numbering
                if (sceneMapping.TitleType != TitleType.Scene)
                {
                    sceneSource = false;
                }
                else if (sceneMapping.ProviderName == "XemService" &&
                         sceneMapping.SceneVolumeNumber.NonNegative().HasValue &&
                         parsedWorkInfo.VolumeNumber == 1 &&
                         sceneMapping.SceneVolumeNumber != parsedWorkInfo.VolumeNumber)
                {
                    remoteWork.MappedVolumeNumber = sceneMapping.SceneVolumeNumber.Value;
                }
            }

            if (series == null)
            {
                var seriesMatch = FindSeries(parsedWorkInfo, bakaId, sceneMapping, searchCriteria, externalIds);

                if (seriesMatch != null)
                {
                    series = seriesMatch.Series;
                    remoteWork.SeriesMatchType = seriesMatch.MatchType;
                }
            }

            if (series != null)
            {
                remoteWork.Series = series;

                if (remoteWork.MappedVolumeNumber.HasValue &&
                    ValidateParsedWorkInfo.ValidateForSeriesType(parsedWorkInfo, series))
                {
                    remoteWork.Chapters = GetChapters(parsedWorkInfo, series, remoteWork.MappedVolumeNumber.Value, sceneSource, searchCriteria);
                }
            }

            remoteWork.Languages = parsedWorkInfo.Languages;

            if (remoteWork.Chapters == null)
            {
                remoteWork.Chapters = new List<Chapter>();
            }

            if (searchCriteria != null)
            {
                var requestedChapters = searchCriteria.Chapters.ToDictionaryIgnoreDuplicates(v => v.Id);
                remoteWork.ChapterRequested = remoteWork.Chapters.Any(v => requestedChapters.ContainsKey(v.Id));
            }

            return remoteWork;
        }

        public List<Chapter> GetChapters(ParsedWorkInfo parsedWorkInfo, Series series, bool sceneSource, SearchCriteriaBase searchCriteria = null)
        {
            if (sceneSource)
            {
                var remoteWork = Map(parsedWorkInfo, 0, series, searchCriteria);

                return remoteWork.Chapters;
            }

            if (!parsedWorkInfo.VolumeNumber.HasValue)
            {
                return new List<Chapter>();
            }

            return GetChapters(parsedWorkInfo, series, parsedWorkInfo.VolumeNumber.Value, sceneSource, searchCriteria);
        }

        private List<Chapter> GetChapters(ParsedWorkInfo parsedWorkInfo, Series series, int mappedVolumeNumber, bool sceneSource, SearchCriteriaBase searchCriteria)
        {
            if (parsedWorkInfo.FullVolume)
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

            if (parsedWorkInfo.IsDaily)
            {
                var chapterInfo = GetDailyChapter(series, parsedWorkInfo.ReleaseDate, parsedWorkInfo.DailyPart, searchCriteria);

                if (chapterInfo != null)
                {
                    return new List<Chapter> { chapterInfo };
                }

                return new List<Chapter>();
            }

            if (parsedWorkInfo.IsAbsoluteNumbering)
            {
                return GetAnimeChapters(series, parsedWorkInfo, mappedVolumeNumber, sceneSource, searchCriteria);
            }

            if (parsedWorkInfo.IsPossibleSceneVolumeSpecial)
            {
                var parsedSpecialChapterInfo = ParseSpecialChapterTitle(parsedWorkInfo, parsedWorkInfo.ReleaseTitle, series);

                if (parsedSpecialChapterInfo != null)
                {
                    // Use the volume number and disable scene source since the volume/chapter numbers that were returned are not scene numbers
                    return GetStandardChapters(series, parsedSpecialChapterInfo, parsedSpecialChapterInfo.VolumeNumber.Value, false, searchCriteria);
                }
            }

            if (parsedWorkInfo.Special && mappedVolumeNumber != 0)
            {
                return new List<Chapter>();
            }

            return GetStandardChapters(series, parsedWorkInfo, mappedVolumeNumber, sceneSource, searchCriteria);
        }

        public ParsedWorkInfo ParseSpecialChapterTitle(ParsedWorkInfo parsedWorkInfo, string releaseTitle, int bakaId, SearchCriteriaBase searchCriteria = null, Dictionary<string, string> externalIds = null)
        {
            if (searchCriteria != null)
            {
                if (bakaId != 0 && bakaId == searchCriteria.Series.BakaId)
                {
                    return ParseSpecialChapterTitle(parsedWorkInfo, releaseTitle, searchCriteria.Series);
                }

                if (externalIds != null)
                {
                    foreach (var (name, id) in externalIds)
                    {
                        var link = _externalLinkService.FindBySeriesIdAndName(searchCriteria.Series.Id, name);
                        if (link != null && link.ExternalId == id)
                        {
                            return ParseSpecialChapterTitle(parsedWorkInfo, releaseTitle, searchCriteria.Series);
                        }
                    }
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

            if (series == null && externalIds != null)
            {
                foreach (var (name, id) in externalIds)
                {
                    var externalLink = _externalLinkService.FindByExternalId(name, id);
                    if (externalLink != null)
                    {
                        series = _seriesService.GetSeries(externalLink.SeriesId);

                        if (series != null)
                        {
                            break;
                        }
                    }
                }
            }

            if (series == null)
            {
                _logger.Debug("No matching series {0}", releaseTitle);
                return null;
            }

            return ParseSpecialChapterTitle(parsedWorkInfo, releaseTitle, series);
        }

        public ParsedWorkInfo ParseSpecialChapterTitle(ParsedWorkInfo parsedWorkInfo, string releaseTitle, Series series)
        {
            // SxxE00 chapters are sometimes mapped via TheXEM, don't use chapter title parsing in that case.
            if (parsedWorkInfo != null && parsedWorkInfo.IsPossibleSceneVolumeSpecial && series.UseSceneNumbering)
            {
                if (_chapterService.FindChaptersBySceneNumbering(series.Id, parsedWorkInfo.VolumeNumber.Value, 0).Any())
                {
                    return parsedWorkInfo;
                }
            }

            // find special chapter in series volume 0
            var chapter = _chapterService.FindChapterByTitle(series.Id, 0, releaseTitle);

            if (chapter != null)
            {
                // create parsed info from tv chapter
                var info = new ParsedWorkInfo
                {
                    ReleaseTitle = releaseTitle,
                    SeriesTitle = series.Title,
                    SeriesTitleInfo = new SeriesTitleInfo
                        {
                            Title = series.Title
                        },
                    VolumeNumber = chapter.VolumeNumber,
                    ChapterNumbers = [chapter.ChapterNumber],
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

        private FindSeriesResult FindSeries(ParsedWorkInfo parsedWorkInfo, int bakaId, SceneMapping sceneMapping, SearchCriteriaBase searchCriteria, Dictionary<string, string> externalIds = null)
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
                    _logger.Debug("No matching series {0}", parsedWorkInfo.SeriesTitle);
                    return null;
                }

                return new FindSeriesResult(series, SeriesMatchType.Alias);
            }

            if (searchCriteria != null)
            {
                if (searchCriteria.Series.CleanTitle == parsedWorkInfo.SeriesTitle.CleanSeriesTitle())
                {
                    return new FindSeriesResult(searchCriteria.Series, SeriesMatchType.Title);
                }

                if (bakaId > 0 && bakaId == searchCriteria.Series.BakaId)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching series by BAKA ID {0}, an alias may be needed for: {1}", bakaId, parsedWorkInfo.SeriesTitle)
                           .Property("BakaId", bakaId)
                           .Property("ParsedWorkInfo", parsedWorkInfo)
                           .WriteSentryWarn("BakaIdMatch", bakaId.ToString(), parsedWorkInfo.SeriesTitle)
                           .Log();

                    return new FindSeriesResult(searchCriteria.Series, SeriesMatchType.Id);
                }

                if (externalIds != null)
                {
                    foreach (var (name, id) in externalIds)
                    {
                        var link = _externalLinkService.FindBySeriesIdAndName(searchCriteria.Series.Id, name);
                        if (link != null && link.ExternalId == id)
                        {
                            _logger.ForDebugEvent()
                                   .Message("Found matching series by {0} ID {1}, an alias may be needed for: {2}", name, id, parsedWorkInfo.SeriesTitle)
                                   .Property("ExternalId", id)
                                   .Property("ParsedWorkInfo", parsedWorkInfo)
                                   .Log();

                            return new FindSeriesResult(searchCriteria.Series, SeriesMatchType.Id);
                        }
                    }
                }
            }

            var matchType = SeriesMatchType.Unknown;
            series = _seriesService.FindByTitle(parsedWorkInfo.SeriesTitle);

            if (series != null)
            {
                matchType = SeriesMatchType.Title;
            }

            if (series == null && parsedWorkInfo.SeriesTitleInfo.AllTitles != null)
            {
                series = GetSeriesByAllTitles(parsedWorkInfo);
                matchType = SeriesMatchType.Title;
            }

            if (series == null && parsedWorkInfo.SeriesTitleInfo.Year > 0)
            {
                series = _seriesService.FindByTitle(parsedWorkInfo.SeriesTitleInfo.TitleWithoutYear, parsedWorkInfo.SeriesTitleInfo.Year);
                matchType = SeriesMatchType.Title;

                if (series == null)
                {
                    series = GetSeriesAliasTitleAndYear(parsedWorkInfo);
                    matchType = SeriesMatchType.Alias;
                }
            }

            if (series == null && bakaId > 0)
            {
                series = _seriesService.FindByBakaId(bakaId);

                if (series != null)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching series by BAKA ID {0}, an alias may be needed for: {1}", bakaId, parsedWorkInfo.SeriesTitle)
                           .Property("BakaId", bakaId)
                           .Property("ParsedWorkInfo", parsedWorkInfo)
                           .WriteSentryWarn("BakaIdMatch", bakaId.ToString(), parsedWorkInfo.SeriesTitle)
                           .Log();

                    matchType = SeriesMatchType.Id;
                }
            }

            if (series == null && externalIds != null)
            {
                foreach (var (name, id) in externalIds)
                {
                    var externalLink = _externalLinkService.FindByExternalId(name, id);
                    if (externalLink != null)
                    {
                        var linkedSeries = _seriesService.GetSeries(externalLink.SeriesId);

                        if (linkedSeries != null)
                        {
                            series = linkedSeries;
                            _logger.ForDebugEvent()
                                   .Message("Found matching series by {0} ID {1}, an alias may be needed for: {2}", name, id, parsedWorkInfo.SeriesTitle)
                                   .Property("ExternalId", id)
                                   .Property("ParsedWorkInfo", parsedWorkInfo)
                                   .Log();
                            matchType = SeriesMatchType.Id;
                            break;
                        }
                    }
                }
            }

            if (series == null)
            {
                _logger.Debug("No matching series {0}", parsedWorkInfo.SeriesTitle);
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

        private List<Chapter> GetAnimeChapters(Series series, ParsedWorkInfo parsedWorkInfo, int volumeNumber, bool sceneSource, SearchCriteriaBase searchCriteria)
        {
            var result = new List<Chapter>();

            var sceneVolumeNumber = _sceneMappingService.GetSceneVolumeNumber(parsedWorkInfo.SeriesTitle, parsedWorkInfo.ReleaseTitle);

            foreach (var absoluteChapterNumber in parsedWorkInfo.AbsoluteChapterNumbers)
            {
                var chapters = new List<Chapter>();

                if (parsedWorkInfo.Special)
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
                    else if (parsedWorkInfo.VolumeNumber > 1 && parsedWorkInfo.ChapterNumbers.Empty())
                    {
                        chapters = _chapterService.FindChaptersBySceneNumbering(series.Id, parsedWorkInfo.VolumeNumber.Value, absoluteChapterNumber);

                        if (chapters.Empty())
                        {
                            var chapter = _chapterService.FindChapter(series.Id, parsedWorkInfo.VolumeNumber.Value, absoluteChapterNumber);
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

        private List<Chapter> GetStandardChapters(Series series, ParsedWorkInfo parsedWorkInfo, int mappedVolumeNumber, bool sceneSource, SearchCriteriaBase searchCriteria)
        {
            var result = new List<Chapter>();

            if (parsedWorkInfo.ChapterNumbers == null)
            {
                return new List<Chapter>();
            }

            foreach (var chapterNumber in parsedWorkInfo.ChapterNumbers)
            {
                if (series.UseSceneNumbering && sceneSource)
                {
                    var chapters = new List<Chapter>();

                    if (searchCriteria != null)
                    {
                        chapters = searchCriteria.Chapters.Where(e => e.SceneVolumeNumber == parsedWorkInfo.VolumeNumber &&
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
                    _logger.Debug("Unable to find {0}", parsedWorkInfo);
                }
            }

            return result;
        }
    }
}
