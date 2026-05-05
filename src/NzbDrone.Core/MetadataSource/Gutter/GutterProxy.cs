using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MetadataSource.Gutter.Resource;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.MetadataSource.Gutter
{
    public class GutterProxy(IHttpClient httpClient,
                        IOcularrCloudRequestBuilder requestBuilder,
                        ISeriesService seriesService,
                        Logger logger) : IProvideSeriesInfo, IProvideExternalLinks, ISearchForNewSeries
    {
        private readonly IHttpClient _httpClient = httpClient;
        private readonly Logger _logger = logger;
        private readonly ISeriesService _seriesService = seriesService;
        private readonly IHttpRequestBuilderFactory _requestBuilder = requestBuilder.GutterApi;

        public Tuple<Series, List<Chapter>> GetSeriesInfo(int bakaSeriesId)
        {
            var httpRequest = _requestBuilder.Create()
                                             .SetSegment("route", $"series/{bakaSeriesId}")
                                             .Build();

            httpRequest.AllowAutoRedirect = true;
            httpRequest.SuppressHttpError = true;

            var httpResponse = _httpClient.Get(httpRequest, GutterJsonContext.Default.SeriesResource);

            if (httpResponse.HasHttpError)
            {
                if (httpResponse.StatusCode == HttpStatusCode.NotFound)
                {
                    throw new SeriesNotFoundException(bakaSeriesId);
                }
                else
                {
                    throw new HttpException(httpRequest, httpResponse);
                }
            }

            var chapters = httpResponse.Resource.Chapters.Select(MapChapter);
            var series = MapSeries(httpResponse.Resource);

            return new Tuple<Series, List<Chapter>>(series, [.. chapters]);
        }

        public List<Series> SearchForNewSeriesByExternalId(string source, string id) => SearchByPrefix($"{source}/{id}");

        public List<Series> SearchForNewSeriesByExternalLink(Uri uri)
        {
            if (uri == null || !uri.IsAbsoluteUri)
            {
                return [];
            }

            return SearchByPrefix($"uri/{Uri.EscapeDataString(uri.AbsoluteUri)}");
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

                if (lowerTitle.StartsWith("baka:") || lowerTitle.StartsWith("bakaid:"))
                {
                    var slug = lowerTitle.Split(':')[1].Trim();

                    if (slug.IsNullOrWhiteSpace() || slug.Any(char.IsWhiteSpace) || !int.TryParse(slug, out var bakaId) || bakaId <= 0)
                    {
                        return [];
                    }

                    try
                    {
                        var existingSeries = _seriesService.FindByBakaId(bakaId);
                        if (existingSeries != null)
                        {
                            return [existingSeries];
                        }

                        return [GetSeriesInfo(bakaId).Item1];
                    }
                    catch (SeriesNotFoundException)
                    {
                        return [];
                    }
                }

                var httpRequest = _requestBuilder.Create()
                                                 .SetSegment("route", "search")
                                                 .AddQueryParam("q", title.ToLower().Trim())
                                                 .Build();

                var httpResponse = _httpClient.Get(httpRequest, GutterJsonContext.Default.SearchResponse);

                return httpResponse.Resource.Results?.Records?.SelectList(MapSearchResult) ?? new List<Series>();
            }
            catch (HttpException ex)
            {
                _logger.Warn(ex);
                throw new GutterException("Search for '{0}' failed. Unable to communicate with Gutter. {1}", ex, title, ex.Message);
            }
            catch (WebException ex)
            {
                _logger.Warn(ex);
                throw new GutterException("Search for '{0}' failed. Unable to communicate with Gutter. {1}", ex, title, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex);
                throw new GutterException("Search for '{0}' failed. Invalid response received from Gutter. {1}", ex, title, ex.Message);
            }
        }

        public List<ExternalLink> GetExternalLinks(int bakaSeriesId)
        {
            var httpRequest = _requestBuilder.Create()
                                             .SetSegment("route", $"series/{bakaSeriesId}")
                                             .Build();

            httpRequest.AllowAutoRedirect = true;
            httpRequest.SuppressHttpError = true;

            var httpResponse = _httpClient.Get(httpRequest, GutterJsonContext.Default.SeriesResource);

            if (httpResponse.HasHttpError)
            {
                if (httpResponse.StatusCode == HttpStatusCode.NotFound)
                {
                    return [];
                }
                else
                {
                    throw new HttpException(httpRequest, httpResponse);
                }
            }

            return MapExternalLinks(httpResponse.Resource);
        }

        private List<Series> SearchByPrefix(string routeSuffix)
        {
            try
            {
                var httpRequest = _requestBuilder.Create()
                                                 .SetSegment("route", $"series/{routeSuffix}")
                                                 .Build();

                httpRequest.AllowAutoRedirect = true;
                httpRequest.SuppressHttpError = true;

                var httpResponse = _httpClient.Get(httpRequest, GutterJsonContext.Default.SeriesResource);

                if (httpResponse.HasHttpError)
                {
                    return new List<Series>();
                }

                return [MapSearchResult(httpResponse.Resource)];
            }
            catch (Exception ex)
            {
                _logger.Warn(ex);
                return [];
            }
        }

        private Series MapSearchResult(SeriesResource show)
        {
            var series = _seriesService.FindByBakaId(show.SeriesId);

            if (series == null)
            {
                series = MapSeries(show);
            }

            return series;
        }

        private static List<ExternalLink> MapExternalLinks(SeriesResource show)
        {
            var links = new List<ExternalLink>();

            if (show.ExternalLinks == null)
            {
                return links;
            }

            foreach (var link in show.ExternalLinks.Where(l => l.RelationshipType == 1))
            {
                if (link.Url.IsNullOrWhiteSpace())
                {
                    continue;
                }

                links.Add(new ExternalLink
                {
                    Name = link.Name,
                    ExternalId = link.ExternalId,
                    Url = link.Url
                });
            }

            return links;
        }

        private Series MapSeries(SeriesResource gutterSeries)
        {
            var series = new Series();
            series.BakaId = gutterSeries.SeriesId;

            series.Title = gutterSeries.Title;
            series.CleanTitle = Parser.Parser.CleanSeriesTitle(gutterSeries.Title);
            series.SortTitle = SeriesTitleNormalizer.Normalize(gutterSeries.Title, gutterSeries.SeriesId);

            series.OriginalLanguage = gutterSeries.OriginalLanguage.IsNotNullOrWhiteSpace()
                ? IsoLanguages.Find(gutterSeries.OriginalLanguage.ToLower())?.Language ?? Language.English
                : Language.English;

            if (gutterSeries.FirstReleased != null)
            {
                if (DateTime.TryParseExact(gutterSeries.FirstReleased, "yyyy-MM-dd", DateTimeFormatInfo.InvariantInfo, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var fullDate))
                {
                    series.FirstReleased = fullDate;
                }
                else if (DateTime.TryParseExact(gutterSeries.FirstReleased, "yyyy", DateTimeFormatInfo.InvariantInfo, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var yearDate))
                {
                    series.FirstReleased = yearDate;
                }

                if (series.FirstReleased.HasValue)
                {
                    series.Year = series.FirstReleased.Value.Year;
                }
            }

            if (gutterSeries.LastReleased != null)
            {
                if (DateTime.TryParseExact(gutterSeries.LastReleased, "yyyy-MM-dd", DateTimeFormatInfo.InvariantInfo, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var lastReleasedDate))
                {
                    series.LastReleased = lastReleasedDate;
                }
            }

            series.Overview = gutterSeries.Overview;
            series.TitleSlug = gutterSeries.Slug;
            series.Status = MapSeriesStatus(gutterSeries.Status);
            series.SeriesType = MapSeriesType(gutterSeries.Type);
            series.Ratings = MapRatings(gutterSeries.Rating);

            if (gutterSeries.PagesPerChapter.HasValue)
            {
                series.PagesPerChapter = gutterSeries.PagesPerChapter.Value;
            }

            if (gutterSeries.ContentRating.IsNotNullOrWhiteSpace())
            {
                series.ContentRating = gutterSeries.ContentRating.ToUpper();
            }

            series.Genres = gutterSeries.Tags ?? new List<string>();
            series.Creators = gutterSeries.Creators?.Select(MapCreator).ToList() ?? new List<Creator>();
            series.Volumes = gutterSeries.Volumes?.Select(MapVolume).ToList() ?? new List<Volume>();
            series.Images = gutterSeries.Images?.Select(MapImage).ToList() ?? new List<MediaCover.MediaCover>();
            series.Monitored = true;

            return series;
        }

        private static Creator MapCreator(Resource.CreatorResource resource)
        {
            var creator = new Creator
            {
                Name = resource.Name,
                Roles = new List<CreatorRole>()
            };

            if (resource.Roles != null)
            {
                foreach (var role in resource.Roles)
                {
                    if (Enum.TryParse<CreatorRole>(role, ignoreCase: true, out var creatorRole))
                    {
                        creator.Roles.Add(creatorRole);
                    }
                }
            }

            return creator;
        }

        private static Chapter MapChapter(Resource.ChapterResource r)
        {
            var chapter = new Chapter();
            chapter.BakaId = r.ChapterId;
            chapter.VolumeNumber = r.VolumeNumber;
            chapter.ChapterNumber = r.ChapterNumber;
            chapter.AbsoluteChapterNumber = r.AbsoluteChapterNumber;
            chapter.Title = r.Title;
            chapter.Overview = r.Overview;
            chapter.ReleaseDate = r.ReleaseDate;
            chapter.PageCount = r.PageCount ?? 0;
            chapter.FinaleType = MapFinaleType(r.FinaleType);

            if (r.ReleaseDateUtc.IsNotNullOrWhiteSpace())
            {
                if (DateTime.TryParse(r.ReleaseDateUtc, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var releaseDateUtc))
                {
                    chapter.ReleaseDateUtc = releaseDateUtc;
                }
            }

            if (r.Images != null && r.Images.Count > 0)
            {
                foreach (var image in r.Images)
                {
                    chapter.Images.Add(new MediaCover.MediaCover(MapCoverType(image.CoverType), image.Url));
                }
            }

            return chapter;
        }

        private static string MapFinaleType(int? finaleType) => finaleType switch
        {
            1 => "season",
            2 => "series",
            _ => null
        };

        private static Volume MapVolume(Resource.VolumeResource v) => new Volume
        {
            VolumeNumber = v.VolumeNumber,
            Images = v.Images?.Select(MapImage).ToList() ?? new List<MediaCover.MediaCover>(),
            Monitored = v.VolumeNumber > -1
        };

        private static SeriesStatusType MapSeriesStatus(string status)
        {
            if (status.IsNullOrWhiteSpace())
            {
                return SeriesStatusType.Unknown;
            }

            return status.ToLowerInvariant() switch
            {
                "completed" => SeriesStatusType.Completed,
                "cancelled" => SeriesStatusType.Cancelled,
                "ongoing" => SeriesStatusType.Ongoing,
                "hiatus" => SeriesStatusType.Hiatus,
                "upcoming" => SeriesStatusType.Upcoming,
                _ => SeriesStatusType.Unknown,
            };
        }

        private static SeriesType MapSeriesType(string type)
        {
            if (type.IsNullOrWhiteSpace())
            {
                return SeriesType.Unknown;
            }

            return type.Trim().ToLowerInvariant() switch
            {
                "manga" => SeriesType.Manga,
                "manhwa" => SeriesType.Manhwa,
                "manhua" => SeriesType.Manhua,
                "comic" => SeriesType.Comic,
                "doujinshi" => SeriesType.Doujinshi,
                "one-shot" or "oneshot" => SeriesType.OneShot,
                _ => SeriesType.Unknown,
            };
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

        private static MediaCover.MediaCover MapImage(ImageResource arg) => new MediaCover.MediaCover
        {
            RemoteUrl = arg.Url,
            CoverType = MapCoverType(arg.CoverType)
        };

        private static MediaCoverTypes MapCoverType(string coverType) => coverType?.ToLower() switch
        {
            "poster" => MediaCoverTypes.Poster,
            "banner" => MediaCoverTypes.Banner,
            "fanart" => MediaCoverTypes.Fanart,
            "clearlogo" => MediaCoverTypes.Clearlogo,
            "screenshot" => MediaCoverTypes.Screenshot,
            _ => MediaCoverTypes.Unknown,
        };
    }
}
