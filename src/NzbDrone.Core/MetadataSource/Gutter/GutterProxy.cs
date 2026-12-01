using System;
using System.Collections.Generic;
using System.Globalization;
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
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.BookMetadata;
using NzbDrone.Core.MetadataSource.Gutter.Resource;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Works;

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

        public GutterProxy(IHttpClient httpClient,
                           IGutterRequestBuilder requestBuilder,
                           ISeriesService seriesService,
                           Logger logger)
        {
            _httpClient = httpClient;
            _requestBuilder = requestBuilder.GutterApi;
            _seriesService = seriesService;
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

            return MapSeriesInfo(httpResponse.Resource, language);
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
                series = MapSeries(show, language);
            }

            return series;
        }

        private static List<SeriesPublisher> MapPublishers(List<PublisherResource> publishers)
        {
            return publishers?.Where(p => p.Name.IsNotNullOrWhiteSpace())
                              .Select(MapPublisher)
                              .DistinctBy(p => new { p.Name, p.Type })
                              .ToList() ?? new List<SeriesPublisher>();
        }

        private static SeriesPublisher MapPublisher(PublisherResource resource)
        {
            var publisher = new SeriesPublisher
            {
                Name = resource.Name,
                Type = PublisherType.Other
            };

            if (Enum.TryParse<PublisherType>(resource.Type, true, out var type) && Enum.IsDefined(type))
            {
                publisher.Type = type;
            }

            return publisher;
        }

        private static readonly CommentLanguage[] AlternativeTitleLanguages =
        {
            new CommentLanguage("Japanese (Romanized)", Language.Japanese),
            new CommentLanguage("Korean (Romanized)", Language.Korean),
            new CommentLanguage("Chinese (Romanized)", Language.Chinese),
            new CommentLanguage("Russian (Romanized)", Language.Russian),
            new CommentLanguage("中文 (繁體)", Language.Chinese),
            new CommentLanguage("Português (Brasil)", Language.PortugueseBrazil),
            new CommentLanguage("Español (Latinoamérica)", Language.SpanishLatino),
            new CommentLanguage("English", Language.English),
            new CommentLanguage("Japanese", Language.Japanese),
            new CommentLanguage("한국어", Language.Korean),
            new CommentLanguage("中文", Language.Chinese),
            new CommentLanguage("Русский", Language.Russian),
            new CommentLanguage("Українська", Language.Ukrainian),
            new CommentLanguage("Português", Language.Portuguese),
            new CommentLanguage("Español", Language.Spanish),
            new CommentLanguage("Deutsch", Language.German),
            new CommentLanguage("Français", Language.French),
            new CommentLanguage("Tiếng Việt", Language.Vietnamese),
            new CommentLanguage("ไทย", Language.Thai),
            new CommentLanguage("Italiano", Language.Italian),
            new CommentLanguage("العربية", Language.Arabic),
            new CommentLanguage("हिन्दी", Language.Hindi),
            new CommentLanguage("Bahasa Indonesia", Language.Indonesian),
            new CommentLanguage("Türkçe", Language.Turkish),
            new CommentLanguage("Polski", Language.Polish),
            new CommentLanguage("Bahasa Melayu", Language.Malay)
        };

        private static List<AlternativeTitle> MapAlternativeTitles(SeriesResource resource, Language originalLanguage)
        {
            return (resource.AlternativeTitles ?? new List<AlternativeTitleResource>())
                .Where(t => t.Title.IsNotNullOrWhiteSpace())
                .Select(t => new AlternativeTitle(t.Title.Trim(), MapAlternativeTitleType(t), MapAlternativeTitleLanguage(t, originalLanguage), t.Comment))
                .ToList();
        }

        internal static AlternativeTitleType MapAlternativeTitleType(AlternativeTitleResource title)
        {
            if (title.Language?.EndsWith("-Latn", StringComparison.OrdinalIgnoreCase) == true ||
                FindCommentLanguage(title.Comment).Comment?.EndsWith("(Romanized)", StringComparison.Ordinal) == true)
            {
                return AlternativeTitleType.Romanized;
            }

            return Enum.IsDefined(typeof(AlternativeTitleType), title.TitleType) ? (AlternativeTitleType)title.TitleType : AlternativeTitleType.Translation;
        }

        internal static Language MapAlternativeTitleLanguage(AlternativeTitleResource title, Language originalLanguage)
        {
            var language = FindLanguage(title.Language);

            if (language != null)
            {
                return language;
            }

            if (title.Comment == "Romanized")
            {
                return originalLanguage;
            }

            return FindCommentLanguage(title.Comment).Language ?? Language.Unknown;
        }

        private static Language FindLanguage(string code)
        {
            if (code.IsNullOrWhiteSpace())
            {
                return null;
            }

            code = code.ToLowerInvariant();

            return (IsoLanguages.Find(code) ?? IsoLanguages.Find(code.Split('-')[0]))?.Language;
        }

        private static CommentLanguage FindCommentLanguage(string comment)
        {
            if (comment.IsNullOrWhiteSpace())
            {
                return default;
            }

            return AlternativeTitleLanguages.FirstOrDefault(l => comment.StartsWith(l.Comment, StringComparison.Ordinal));
        }

        private static List<ExternalLink> MapExternalLinks(List<ExternalLinkResource> externalLinks)
        {
            var links = new List<ExternalLink>();

            if (externalLinks == null)
            {
                return links;
            }

            foreach (var link in externalLinks.Where(l => l.RelationshipType == 1))
            {
                if (link.Name.IsNullOrWhiteSpace() || (link.Url.IsNullOrWhiteSpace() && link.ExternalId.IsNullOrWhiteSpace()))
                {
                    continue;
                }

                links.Add(new ExternalLink
                {
                    Name = link.Name,
                    ExternalId = link.ExternalId,
                    Url = link.Url,
                    RelationshipType = (RelationshipType)link.RelationshipType
                });
            }

            return links;
        }

        private Series MapSeries(SeriesResource gutterSeries, Language language)
        {
            var series = new Series();
            series.Language = language;
            series.ForeignSeriesId = gutterSeries.SeriesId;

            var originalLanguage = gutterSeries.OriginalLanguage.IsNotNullOrWhiteSpace() ? IsoLanguages.Find(gutterSeries.OriginalLanguage.ToLower())?.Language : null;
            var translations = MapTranslations(gutterSeries, originalLanguage ?? Language.English);
            var originalTitle = originalLanguage == null ? null : translations.FirstOrDefault(t => t.Language == originalLanguage)?.Title;
            var cleanOriginalTitle = originalTitle.IsNotNullOrWhiteSpace() ? originalTitle.CleanSeriesTitle() : null;

            if (cleanOriginalTitle.IsNullOrWhiteSpace())
            {
                cleanOriginalTitle = null;
            }

            series.MainTitle = gutterSeries.Title;
            series.MainOverview = gutterSeries.Overview;
            series.OriginalTitle = originalTitle;
            series.CleanOriginalTitle = cleanOriginalTitle;

            series.OriginalLanguage = originalLanguage ?? Language.English;

            series.FirstReleased = ParseReleased(gutterSeries.FirstReleased);
            series.LastReleased = ParseReleased(gutterSeries.LastReleased);

            if (series.FirstReleased.HasValue)
            {
                series.Year = series.FirstReleased.Value.Year;
            }

            series.TitleSlug = gutterSeries.Slug;
            series.Status = MapSeriesStatus(gutterSeries.Status);
            series.SeriesType = MapSeriesType(gutterSeries.Type);
            series.Ordering = DefaultOrdering(series.SeriesType);
            series.Ratings = MapRatings(gutterSeries.Rating);

            if (gutterSeries.PagesPerChapter.HasValue)
            {
                series.PagesPerChapter = gutterSeries.PagesPerChapter.Value;
            }

            if (gutterSeries.ContentRating.IsNotNullOrWhiteSpace())
            {
                series.ContentRating = gutterSeries.ContentRating.ToUpperInvariant();
            }

            series.Genres = gutterSeries.Tags ?? new List<string>();
            series.Creators = gutterSeries.Creators?.Select(MapCreator).ToList() ?? new List<Creator>();
            series.Publishers = MapPublishers(gutterSeries.Publishers);
            series.ChapterTerm = gutterSeries.ChapterTerm?.Trim().ToLowerInvariant() ?? string.Empty;
            series.Images = gutterSeries.Images?.Select(MapImage).ToList() ?? new List<MediaCover.MediaCover>();
            series.ExternalLinks = MapExternalLinks(gutterSeries.ExternalLinks);
            series.Monitored = true;

            series.Translations = translations;
            series.Localize(translations);

            return series;
        }

        private static DateTime? ParseReleaseDate(string value)
        {
            if (value.IsNullOrWhiteSpace())
            {
                return null;
            }

            const DateTimeStyles styles = DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal;

            if (DateTime.TryParseExact(value, "yyyy-MM-dd", DateTimeFormatInfo.InvariantInfo, styles, out var day))
            {
                return day;
            }

            if (DateTime.TryParseExact(value, "yyyy-MM", DateTimeFormatInfo.InvariantInfo, styles, out var month))
            {
                return new DateTime(month.Year, month.Month, DateTime.DaysInMonth(month.Year, month.Month), 0, 0, 0, DateTimeKind.Utc);
            }

            if (DateTime.TryParseExact(value, "yyyy", DateTimeFormatInfo.InvariantInfo, styles, out var year))
            {
                return new DateTime(year.Year, 12, 31, 0, 0, 0, DateTimeKind.Utc);
            }

            if (DateTimeOffset.TryParseExact(value, ["yyyy-MM-ddTHH:mmK", "yyyy-MM-ddTHH:mm:ssK", "yyyy-MM-ddTHH:mm:ss.FFFFFFFK"], DateTimeFormatInfo.InvariantInfo, DateTimeStyles.AssumeUniversal, out var time))
            {
                return time.UtcDateTime;
            }

            return null;
        }

        private static DateTime? ParseReleased(string value)
        {
            return DateTime.TryParseExact(value, ["yyyy-MM-dd", "yyyy-MM", "yyyy"], DateTimeFormatInfo.InvariantInfo, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var date) ? date : null;
        }

        private static List<SeriesTranslation> MapTranslations(SeriesResource resource, Language originalLanguage)
        {
            var titles = (resource.AlternativeTitles ?? new List<AlternativeTitleResource>())
                .Where(t => t.Title.IsNotNullOrWhiteSpace() &&
                            MapAlternativeTitleType(t) != AlternativeTitleType.Romanized &&
                            t.Language?.EndsWith("-Hant", StringComparison.OrdinalIgnoreCase) != true)
                .Select(t => new TranslationTitle(t, MapAlternativeTitleLanguage(t, originalLanguage)))
                .Where(t => t.Language != Language.Unknown)
                .ToList();

            var native = titles.FirstOrDefault(t => t.Language == originalLanguage && t.Title.TitleType == (int)AlternativeTitleType.Native).Title;

            return titles
                .OrderBy(t => ReferenceEquals(t.Title, native) ? 0 : 1)
                .ThenBy(t => t.Title.IsLocalisation ? 0 : 1)
                .GroupBy(t => t.Language)
                .Select(g => new SeriesTranslation
                {
                    Language = g.Key,
                    Title = g.First().Title.Title.Trim(),
                    CleanTitle = g.First().Title.Title.CleanSeriesTitle(),
                    Overview = g.Select(t => t.Title.Overview).FirstOrDefault(o => o.IsNotNullOrWhiteSpace()) ?? resource.Overview
                })
                .ToList();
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

        private SeriesInfo MapSeriesInfo(SeriesResource resource, Language language)
        {
            var series = MapSeries(resource, language);
            var info = new SeriesInfo
            {
                Series = series,
                ExternalLinks = MapExternalLinks(resource.ExternalLinks),
                AlternativeTitles = MapAlternativeTitles(resource, series.OriginalLanguage),
                Translations = resource.AlternativeTitles == null ? null : series.Translations
            };

            var collections = resource.Collections ?? new List<WorkCollectionResource>();

            foreach (var work in resource.Works ?? new List<WorkResource>())
            {
                info.Works.Add(MapWork(work, series.Language, series.OriginalLanguage));
            }

            info.Bindings = resource.Bindings?.Select(b => new ForeignWorkBinding(b.ParentWorkId, b.ChildWorkId)).ToList() ?? new List<ForeignWorkBinding>();
            info.Collections = collections.Select(MapCollection).ToList();
            info.WorkReplacements = resource.WorkReplacements?.Select(r => new WorkReplacement(r.OldId, r.NewId)).ToList() ?? new List<WorkReplacement>();
            info.WorksStale = string.Equals(resource.WorksStatus, "stale", StringComparison.OrdinalIgnoreCase);

            return info;
        }

        private static Work MapWork(WorkResource resource, Language language, Language originalLanguage)
        {
            var work = new Work
            {
                ForeignWorkId = resource.Id,
                Kind = MapWorkKind(resource.Kind),
                CountType = resource.CountType.EqualsIgnoreCase("extra") ? WorkCountType.Extra : WorkCountType.Main,
                Number = resource.Number,
                NumberLabel = string.Equals(resource.NumberLabel, "[nn]", StringComparison.OrdinalIgnoreCase) ? null : resource.NumberLabel,
                MainTitle = resource.Title,
                Titles = MapWorkTitles(resource.Titles),
                Overview = resource.Overview,
                ReleaseDate = resource.ReleaseDate,
                PageCount = resource.PageCount,
                Isbn = IsbnValidator.ToIsbn13(resource.Isbn),
                ExternalLinks = MapExternalLinks(resource.ExternalLinks)
            };

            work.Title = work.PickTitle(language, originalLanguage);
            work.ReleaseDateUtc = ParseReleaseDate(resource.ReleaseDate);

            if (resource.ImageUrl.IsNotNullOrWhiteSpace())
            {
                work.Images.Add(new MediaCover.MediaCover(MediaCoverTypes.Poster, resource.ImageUrl));
            }

            return work;
        }

        private static List<WorkTitle> MapWorkTitles(List<WorkTitleResource> titles)
        {
            return (titles ?? new List<WorkTitleResource>())
                .Where(t => t.Title.IsNotNullOrWhiteSpace() && t.Language?.EndsWith("-Hant", StringComparison.OrdinalIgnoreCase) != true)
                .Select(t => new WorkTitle { Language = FindLanguage(t.Language), Title = t.Title.Trim() })
                .Where(t => t.Language != null && t.Language != Language.Unknown)
                .DistinctBy(t => t.Language)
                .ToList();
        }

        private static ForeignWorkCollection MapCollection(WorkCollectionResource resource)
        {
            var collection = new WorkCollection
            {
                ForeignCollectionId = resource.CollectionId,
                Kind = MapWorkKind(resource.Kind),
                Language = resource.Language,
                Medium = resource.Medium,
                Format = resource.Format,
                ForeignEditionId = resource.EditionId,
                EditionName = resource.EditionName
            };

            return new ForeignWorkCollection(collection, resource.WorkIds ?? new List<Guid>());
        }

        private static WorkKind MapWorkKind(string kind) => kind?.ToLowerInvariant() switch
        {
            "chapter" => WorkKind.Chapter,
            "volume" => WorkKind.Volume,
            "magazine" => WorkKind.Magazine,
            "partial" => WorkKind.PartialChapter,
            _ => WorkKind.Unknown
        };

        private static Order DefaultOrdering(SeriesType seriesType) => seriesType switch
        {
            SeriesType.Manhwa or SeriesType.Manhua or SeriesType.Comic or SeriesType.Doujinshi or SeriesType.OneShot => Order.Sequential,
            SeriesType.Magazine => Order.Chronological,
            _ => Order.Hierarchical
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
                "magazine" => SeriesType.Magazine,
                "novel" => SeriesType.Novel,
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

        private readonly record struct CommentLanguage(string Comment, Language Language);

        private readonly record struct TranslationTitle(AlternativeTitleResource Title, Language Language);
    }
}
