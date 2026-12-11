using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.Json.Serialization.Metadata;
using System.Text.RegularExpressions;
using System.Threading;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MetadataSource.Gutter.Resource;

namespace NzbDrone.Core.MetadataSource.Gutter
{
    public class GutterProxy : IProvideSeriesInfo, ISearchForNewSeries
    {
        private const int MaxAttempts = 4;
        private static readonly TimeSpan MaxRetryAfter = TimeSpan.FromSeconds(10);
        private static readonly string[] MangaBakaPrefixes = ["baka", "bakaid", "mb", "mbid", "mangabaka", "mangabakaid"];
        private static readonly Regex IdTermRegex = new(@"\A(?<prefix>[A-Za-z][A-Za-z0-9_-]*):(?<id>\S+)\z", RegexOptions.Compiled);

        private readonly IHttpClient _httpClient;
        private readonly Logger _logger;
        private readonly ISeriesService _seriesService;
        private readonly IHttpRequestBuilderFactory _requestBuilder;
        private readonly IGutterSeriesMapper _seriesMapper;

        public GutterProxy(IHttpClient httpClient,
                           IGutterRequestBuilder requestBuilder,
                           ISeriesService seriesService,
                           IGutterSeriesMapper seriesMapper,
                           Logger logger)
        {
            _httpClient = httpClient;
            _requestBuilder = requestBuilder.GutterApi;
            _seriesService = seriesService;
            _seriesMapper = seriesMapper;
            _logger = logger;
        }

        public SeriesInfo GetSeriesInfo(Guid foreignSeriesId, Language language)
        {
            var httpRequest = _requestBuilder.Create()
                                             .SetSegment("route", $"series/{foreignSeriesId}")
                                             .Build();

            httpRequest.AllowAutoRedirect = true;
            httpRequest.SuppressHttpError = true;

            var httpResponse = Get(httpRequest, GutterJsonContext.Default.SeriesResource);

            if (httpResponse.HasHttpError)
            {
                if (httpResponse.StatusCode == HttpStatusCode.NotFound)
                {
                    throw new SeriesNotFoundException(foreignSeriesId);
                }
                else
                {
                    throw new HttpException(httpRequest, httpResponse);
                }
            }

            return _seriesMapper.MapSeriesInfo(httpResponse.Resource, language);
        }

        public List<Series> SearchForNewSeriesByExternalId(string source, string id, Language language) => WithoutNovels(SearchByPrefix($"{source}/{id}", language));

        public List<Series> SearchForNewSeriesByExternalLink(Uri uri, Language language)
        {
            if (uri == null || !uri.IsAbsoluteUri)
            {
                return [];
            }

            return WithoutNovels(SearchByPrefix($"uri/{Uri.EscapeDataString(uri.AbsoluteUri)}", language));
        }

        public List<Series> SearchForNewSeriesByWorkId(string source, string id, Language language) => WithoutNovels(SearchByPrefix($"work/{source}/{id}", language));

        public List<Series> SearchForNewSeriesByWorkLink(Uri uri, Language language)
        {
            if (uri == null || !uri.IsAbsoluteUri)
            {
                return [];
            }

            return WithoutNovels(SearchByPrefix($"work/uri/{Uri.EscapeDataString(uri.AbsoluteUri)}", language));
        }

        public List<Series> SearchForNewSeries(string title, Language language) => SearchForNewSeries(title, language, null);

        public List<Series> SearchForNewSeries(string title, Language language, IReadOnlyCollection<string> contentRatings) => WithoutNovels(Search(title, language, contentRatings));

        private static bool HasAllowedContentRating(Series series, List<string> ratings)
        {
            var rating = series.ContentRating?.Trim();

            return rating.IsNullOrWhiteSpace() ||
                   rating.Equals("unknown", StringComparison.OrdinalIgnoreCase) ||
                   ratings.Contains(rating, StringComparer.OrdinalIgnoreCase);
        }

        private static List<Series> WithoutNovels(List<Series> series)
        {
            return series.Where(s => s.SeriesType != SeriesType.Novel).ToList();
        }

        private List<Series> Search(string title, Language language, IReadOnlyCollection<string> contentRatings)
        {
            if (title.IsPathValid(PathValidationType.AnyOs))
            {
                throw new InvalidSearchTermException("Invalid search term '{0}'", title);
            }

            try
            {
                var lowerTitle = title.ToLowerInvariant();

                if (lowerTitle.Contains(':') && MangaBakaPrefixes.Contains(lowerTitle.Split(':')[0]))
                {
                    var slug = lowerTitle.Split(':')[1].Trim();

                    if (slug.IsNullOrWhiteSpace() || slug.Any(char.IsWhiteSpace) || !int.TryParse(slug, out var bakaId) || bakaId <= 0)
                    {
                        return [];
                    }

                    return LookupByPrefix($"MangaBaka/{bakaId}", language);
                }

                if (lowerTitle.StartsWith("gutter:") || lowerTitle.StartsWith("gutterid:"))
                {
                    var slug = lowerTitle.Split(':')[1].Trim();

                    if (slug.IsNullOrWhiteSpace() || slug.Any(char.IsWhiteSpace) || !Guid.TryParse(slug, out var foreignSeriesId) || foreignSeriesId == Guid.Empty)
                    {
                        return [];
                    }

                    try
                    {
                        var existingSeries = _seriesService.FindByForeignSeriesId(foreignSeriesId);

                        if (existingSeries != null)
                        {
                            return [existingSeries];
                        }

                        return [GetSeriesInfo(foreignSeriesId, language).Series];
                    }
                    catch (SeriesNotFoundException)
                    {
                        return [];
                    }
                }

                if (Uri.TryCreate(title.Trim(), UriKind.Absolute, out var link) && (link.Scheme == Uri.UriSchemeHttp || link.Scheme == Uri.UriSchemeHttps))
                {
                    var linkRoute = ComicMetadataLinks.IsComicVineIssue(link.AbsoluteUri) ? "work/uri" : "uri";

                    return LookupByPrefix($"{linkRoute}/{Uri.EscapeDataString(link.AbsoluteUri)}", language);
                }

                var idTerm = IdTermRegex.Match(title.Trim());

                if (idTerm.Success && GutterSearchTerm.IdRoute(idTerm.Groups["prefix"].Value, idTerm.Groups["id"].Value) is { } route)
                {
                    var found = LookupByPrefix(route, language);

                    if (found.Any())
                    {
                        return found;
                    }
                }

                var searchTerm = GutterSearchTerm.Parse(title);

                if (searchTerm.Query.IsNullOrWhiteSpace())
                {
                    return [];
                }

                var requestBuilder = _requestBuilder.Create()
                                                    .SetSegment("route", "search")
                                                    .AddQueryParam("q", searchTerm.Query.ToLower());

                searchTerm.Tags.ForEach(t => requestBuilder.AddQueryParam("tags", t));
                searchTerm.Creators.ForEach(c => requestBuilder.AddQueryParam("creators", c));
                searchTerm.Publishers.ForEach(p => requestBuilder.AddQueryParam("publishers", p));

                var ratings = contentRatings?.Where(r => r.IsNotNullOrWhiteSpace()).Select(r => r.Trim().ToLowerInvariant()).Where(r => r != "unknown").Distinct().ToList() ?? new List<string>();

                ratings.ForEach(r => requestBuilder.AddQueryParam("contentRatings", r));

                var httpRequest = requestBuilder.Build();

                var httpResponse = Get(httpRequest, GutterJsonContext.Default.SearchResponse);

                var results = httpResponse.Resource.Results?.Records?.SelectList(r => MapSearchResult(r, language)) ?? new List<Series>();

                return ratings.Any() ? results.Where(s => HasAllowedContentRating(s, ratings)).ToList() : results;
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

        private List<Series> SearchByPrefix(string routeSuffix, Language language)
        {
            try
            {
                return LookupByPrefix(routeSuffix, language);
            }
            catch (HttpException ex)
            {
                _logger.Warn(ex);
                throw new GutterException("Lookup '{0}' failed. Unable to communicate with Gutter. {1}", ex, routeSuffix, ex.Message);
            }
            catch (WebException ex)
            {
                _logger.Warn(ex);
                throw new GutterException("Lookup '{0}' failed. Unable to communicate with Gutter. {1}", ex, routeSuffix, ex.Message);
            }
            catch (System.Net.Http.HttpRequestException ex)
            {
                _logger.Warn(ex);
                throw new GutterException("Lookup '{0}' failed. Unable to communicate with Gutter. {1}", ex, routeSuffix, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex);
                throw new GutterException("Lookup '{0}' failed. Invalid response received from Gutter. {1}", ex, routeSuffix, ex.Message);
            }
        }

        private List<Series> LookupByPrefix(string routeSuffix, Language language)
        {
            var httpRequest = _requestBuilder.Create()
                                             .SetSegment("route", $"series/{routeSuffix}")
                                             .Build();

            httpRequest.AllowAutoRedirect = true;
            httpRequest.SuppressHttpError = true;

            var httpResponse = Get(httpRequest, GutterJsonContext.Default.SeriesResource);

            if (httpResponse.HasHttpError)
            {
                if (httpResponse.StatusCode == HttpStatusCode.NotFound)
                {
                    return [];
                }

                if (httpResponse.StatusCode == HttpStatusCode.BadRequest)
                {
                    _logger.Warn("Gutter rejected lookup '{0}'", routeSuffix);
                    return [];
                }

                throw new HttpException(httpRequest, httpResponse);
            }

            return [MapSearchResult(httpResponse.Resource, language)];
        }

        private HttpResponseAot<T> Get<T>(HttpRequest httpRequest, JsonTypeInfo<T> jsonTypeInfo)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    var httpResponse = _httpClient.Get(httpRequest, jsonTypeInfo);

                    if (httpResponse.StatusCode != HttpStatusCode.TooManyRequests || !WaitForRetry(new TooManyRequestsException(httpRequest, httpResponse).RetryAfter, attempt))
                    {
                        return httpResponse;
                    }
                }
                catch (TooManyRequestsException ex)
                {
                    if (!WaitForRetry(ex.RetryAfter, attempt))
                    {
                        throw;
                    }
                }
            }
        }

        private bool WaitForRetry(TimeSpan retryAfter, int attempt)
        {
            if (attempt >= MaxAttempts || retryAfter > MaxRetryAfter)
            {
                return false;
            }

            var wait = retryAfter > TimeSpan.Zero ? retryAfter : TimeSpan.FromSeconds(attempt);

            _logger.Debug("Gutter rate limit reached, retrying in {0}", wait);
            Thread.Sleep(wait);

            return true;
        }

        private Series MapSearchResult(SeriesResource show, Language language)
        {
            var series = _seriesService.FindByForeignSeriesId(show.SeriesId);

            if (series == null)
            {
                series = _seriesMapper.MapSeries(show, language);
            }

            return series;
        }
    }
}
