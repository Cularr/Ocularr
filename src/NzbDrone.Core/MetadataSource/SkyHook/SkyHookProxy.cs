using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using NLog;
using NzbDrone.Common.Cloud;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DataAugmentation.DailySeries;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MetadataSource.SkyHook.Resource;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.MetadataSource.SkyHook
{
    public class SkyHookProxy : IProvideSeriesInfo, IProvideExternalLinks, ISearchForNewSeries
    {
        private readonly IHttpClient _httpClient;
        private readonly Logger _logger;
        private readonly ISeriesService _seriesService;
        private readonly IDailySeriesService _dailySeriesService;
        private readonly IHttpRequestBuilderFactory _requestBuilder;

        public SkyHookProxy(IHttpClient httpClient,
                            ISonarrCloudRequestBuilder requestBuilder,
                            ISeriesService seriesService,
                            IDailySeriesService dailySeriesService,
                            Logger logger)
        {
            _httpClient = httpClient;
            _requestBuilder = requestBuilder.SkyHookTvdb;
            _logger = logger;
            _seriesService = seriesService;
            _dailySeriesService = dailySeriesService;
            _requestBuilder = requestBuilder.SkyHookTvdb;
        }

        public Tuple<Series, List<Chapter>> GetSeriesInfo(int tvdbSeriesId)
        {
            var httpRequest = _requestBuilder.Create()
                                             .SetSegment("route", "shows")
                                             .Resource(tvdbSeriesId.ToString())
                                             .Build();

            httpRequest.AllowAutoRedirect = true;
            httpRequest.SuppressHttpError = true;

            var httpResponse = _httpClient.Get<ShowResource>(httpRequest);

            if (httpResponse.HasHttpError)
            {
                if (httpResponse.StatusCode == HttpStatusCode.NotFound)
                {
                    throw new SeriesNotFoundException(tvdbSeriesId);
                }
                else
                {
                    throw new HttpException(httpRequest, httpResponse);
                }
            }

            var chapters = httpResponse.Resource.Chapters.Select(MapChapter);
            var series = MapSeries(httpResponse.Resource);

            return new Tuple<Series, List<Chapter>>(series, chapters.ToList());
        }

        public List<Series> SearchForNewSeriesByImdbId(string imdbId)
        {
            imdbId = Parser.Parser.NormalizeImdbId(imdbId);

            if (imdbId == null)
            {
                return new List<Series>();
            }

            var results = SearchForNewSeries($"imdb:{imdbId}");

            return results;
        }

        public List<Series> SearchForNewSeriesByAniListId(int aniListId)
        {
            var results = SearchForNewSeries($"anilist:{aniListId}");

            return results;
        }

        public List<Series> SearchForNewSeriesByMyAnimeListId(int malId)
        {
            var results = SearchForNewSeries($"mal:{malId}");

            return results;
        }

        public List<Series> SearchForNewSeriesByTmdbId(int tmdbId)
        {
            var results = SearchForNewSeries($"tmdb:{tmdbId}");

            return results;
        }

        public List<Series> SearchForNewSeries(string title)
        {
            if (title.IsPathValid(PathValidationType.AnyOs))
            {
                throw new InvalidSearchTermException("Invalid search term '{0}'", title);
            }

            try
            {
                var lowerTitle = title.ToLowerInvariant();

                if (lowerTitle.StartsWith("tvdb:") || lowerTitle.StartsWith("tvdbid:"))
                {
                    var slug = lowerTitle.Split(':')[1].Trim();

                    if (slug.IsNullOrWhiteSpace() || slug.Any(char.IsWhiteSpace) || !int.TryParse(slug, out var tvdbId) || tvdbId <= 0)
                    {
                        return new List<Series>();
                    }

                    try
                    {
                        var existingSeries = _seriesService.FindByTvdbId(tvdbId);
                        if (existingSeries != null)
                        {
                            return new List<Series> { existingSeries };
                        }

                        return new List<Series> { GetSeriesInfo(tvdbId).Item1 };
                    }
                    catch (SeriesNotFoundException)
                    {
                        return new List<Series>();
                    }
                }

                var httpRequest = _requestBuilder.Create()
                                                 .SetSegment("route", "search")
                                                 .AddQueryParam("term", title.ToLower().Trim())
                                                 .Build();

                var httpResponse = _httpClient.Get<List<ShowResource>>(httpRequest);

                return httpResponse.Resource.SelectList(MapSearchResult);
            }
            catch (HttpException ex)
            {
                _logger.Warn(ex);
                throw new SkyHookException("Search for '{0}' failed. Unable to communicate with SkyHook. {1}", ex, title, ex.Message);
            }
            catch (WebException ex)
            {
                _logger.Warn(ex);
                throw new SkyHookException("Search for '{0}' failed. Unable to communicate with SkyHook. {1}", ex, title, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex);
                throw new SkyHookException("Search for '{0}' failed. Invalid response received from SkyHook. {1}", ex, title, ex.Message);
            }
        }

        private Series MapSearchResult(ShowResource show)
        {
            var series = _seriesService.FindByTvdbId(show.TvdbId);

            if (series == null)
            {
                series = MapSeries(show);
            }

            return series;
        }

        public List<ExternalLink> GetExternalLinks(int tvdbSeriesId)
        {
            var httpRequest = _requestBuilder.Create()
                                             .SetSegment("route", "shows")
                                             .Resource(tvdbSeriesId.ToString())
                                             .Build();

            httpRequest.AllowAutoRedirect = true;
            httpRequest.SuppressHttpError = true;

            var httpResponse = _httpClient.Get<ShowResource>(httpRequest);

            if (httpResponse.HasHttpError)
            {
                if (httpResponse.StatusCode == HttpStatusCode.NotFound)
                {
                    return new List<ExternalLink>();
                }
                else
                {
                    throw new HttpException(httpRequest, httpResponse);
                }
            }

            return MapExternalLinks(httpResponse.Resource);
        }

        private List<ExternalLink> MapExternalLinks(ShowResource show)
        {
            var links = new List<ExternalLink>();

            if (show.TvRageId.HasValue)
            {
                links.Add(new ExternalLink { Name = "TVRage", ExternalId = show.TvRageId.Value.ToString(), Url = new Uri($"https://www.tvrage.com/shows/id-{show.TvRageId.Value}") });
            }

            if (show.TvMazeId.HasValue)
            {
                links.Add(new ExternalLink { Name = "TVMaze", ExternalId = show.TvMazeId.Value.ToString(), Url = new Uri($"https://www.tvmaze.com/shows/{show.TvMazeId.Value}") });
            }

            if (show.TmdbId.HasValue)
            {
                links.Add(new ExternalLink { Name = "TMDB", ExternalId = show.TmdbId.Value.ToString(), Url = new Uri($"https://www.themoviedb.org/tv/{show.TmdbId.Value}") });
            }

            if (!string.IsNullOrEmpty(show.ImdbId))
            {
                links.Add(new ExternalLink { Name = "IMDb", ExternalId = show.ImdbId, Url = new Uri($"https://www.imdb.com/title/{show.ImdbId}") });
            }

            if (show.MalIds != null)
            {
                foreach (var id in show.MalIds)
                {
                    links.Add(new ExternalLink { Name = "MyAnimeList", ExternalId = id.ToString(), Url = new Uri($"https://myanimelist.net/anime/{id}") });
                }
            }

            if (show.AniListIds != null)
            {
                foreach (var id in show.AniListIds)
                {
                    links.Add(new ExternalLink { Name = "AniList", ExternalId = id.ToString(), Url = new Uri($"https://anilist.co/anime/{id}") });
                }
            }

            return links;
        }

        private Series MapSeries(ShowResource show)
        {
            var series = new Series();
            series.TvdbId = show.TvdbId;

            series.Title = show.Title;
            series.CleanTitle = Parser.Parser.CleanSeriesTitle(show.Title);
            series.SortTitle = SeriesTitleNormalizer.Normalize(show.Title, show.TvdbId);

            series.OriginalLanguage = show.OriginalLanguage.IsNotNullOrWhiteSpace() ?
                IsoLanguages.Find(show.OriginalLanguage.ToLower())?.Language ?? Language.English :
                Language.English;

            if (show.FirstReleased != null)
            {
                series.FirstReleased = DateTime.ParseExact(show.FirstReleased, "yyyy-MM-dd", DateTimeFormatInfo.InvariantInfo, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
                series.Year = series.FirstReleased.Value.Year;
            }

            if (show.LastReleased != null)
            {
                series.LastReleased = DateTime.ParseExact(show.LastReleased, "yyyy-MM-dd", DateTimeFormatInfo.InvariantInfo, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
            }

            series.Overview = show.Overview;

            if (show.Runtime != null)
            {
                series.PagesPerChapter = show.Runtime.Value;
            }

            series.Publishers = show.Publishers;

            series.ReleaseSchedule = ReleaseSchedule.Unknown;

            series.TitleSlug = show.Slug;
            series.Status = MapSeriesStatus(show.Status);
            series.Ratings = MapRatings(show.Rating);
            series.Genres = show.Genres;
            series.OriginalCountry = show.OriginalCountry;

            if (show.ContentRating.IsNotNullOrWhiteSpace())
            {
                series.ContentRating = show.ContentRating.ToUpper();
            }

            if (_dailySeriesService.IsDailySeries(series.TvdbId))
            {
                series.Ordering = Order.Chronological;
            }

            series.Creators = show.Creators.Select(MapCreators).ToList();
            series.Volumes = show.Volumes.Select(MapVolume).ToList();
            series.Images = show.Images.Select(MapImage).ToList();
            series.Monitored = true;

            return series;
        }

        private static Creator MapCreators(CreatorResource arg)
        {
            var newCreator = new Creator
            {
                Name = arg.Name,

                // TODO: Map character to appropriate CreatorRole when metadata source is updated for manga/comics
                Roles = new List<CreatorRole>()
            };

            if (arg.Image != null)
            {
                newCreator.Images = new List<MediaCover.MediaCover>
                {
                    new MediaCover.MediaCover(MediaCoverTypes.Headshot, arg.Image)
                };
            }

            return newCreator;
        }

        private static Chapter MapChapter(ChapterResource oracleChapter)
        {
            var chapter = new Chapter();
            chapter.TvdbId = oracleChapter.TvdbId;
            chapter.Overview = oracleChapter.Overview;
            chapter.VolumeNumber = oracleChapter.VolumeNumber;
            chapter.ChapterNumber = oracleChapter.ChapterNumber;
            chapter.AbsoluteChapterNumber = oracleChapter.AbsoluteChapterNumber;
            chapter.Title = oracleChapter.Title;
            chapter.ReleasedAfterVolumeNumber = oracleChapter.ReleasedAfterVolumeNumber;
            chapter.ReleasedBeforeVolumeNumber = oracleChapter.ReleasedBeforeVolumeNumber;
            chapter.ReleasedBeforeChapterNumber = oracleChapter.ReleasedBeforeChapterNumber;

            chapter.ReleaseDate = oracleChapter.ReleaseDate;
            chapter.ReleaseDateUtc = oracleChapter.ReleaseDateUtc;
            chapter.PageCount = oracleChapter.Runtime;
            chapter.FinaleType = oracleChapter.FinaleType;

            chapter.Ratings = MapRatings(oracleChapter.Rating);

            // Don't include series fanart images as chapter screenshot
            if (oracleChapter.Image != null)
            {
                chapter.Images.Add(new MediaCover.MediaCover(MediaCoverTypes.Screenshot, oracleChapter.Image));
            }

            return chapter;
        }

        private static Volume MapVolume(VolumeResource volumeResource)
        {
            return new Volume
            {
                VolumeNumber = volumeResource.VolumeNumber,
                Images = volumeResource.Images.Select(MapImage).ToList(),
                Monitored = volumeResource.VolumeNumber > 0
            };
        }

        private static SeriesStatusType MapSeriesStatus(string status)
        {
            if (status.Equals("ended", StringComparison.InvariantCultureIgnoreCase))
            {
                return SeriesStatusType.Ended;
            }

            if (status.Equals("upcoming", StringComparison.InvariantCultureIgnoreCase))
            {
                return SeriesStatusType.Upcoming;
            }

            return SeriesStatusType.Continuing;
        }

        private static Ratings MapRatings(RatingResource rating)
        {
            if (rating == null)
            {
                return new Ratings();
            }

            return new Ratings
            {
                Votes = rating.Count,
                Value = rating.Value
            };
        }

        private static MediaCover.MediaCover MapImage(ImageResource arg)
        {
            return new MediaCover.MediaCover
            {
                RemoteUrl = arg.Url,
                CoverType = MapCoverType(arg.CoverType)
            };
        }

        private static MediaCoverTypes MapCoverType(string coverType)
        {
            switch (coverType.ToLower())
            {
                case "poster":
                    return MediaCoverTypes.Poster;
                case "banner":
                    return MediaCoverTypes.Banner;
                case "fanart":
                    return MediaCoverTypes.Fanart;
                case "clearlogo":
                    return MediaCoverTypes.Clearlogo;
                default:
                    return MediaCoverTypes.Unknown;
            }
        }
    }
}
