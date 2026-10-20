using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text.Json.Serialization.Metadata;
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
using NzbDrone.Core.MetadataSource.Gutter.Resource;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MetadataSource.Gutter
{
    public class GutterProxy(IHttpClient httpClient,
                        IGutterRequestBuilder requestBuilder,
                        ISeriesService seriesService,
                        Logger logger) : IProvideSeriesInfo, ISearchForNewSeries
    {
        private const int MaxAttempts = 4;
        private static readonly TimeSpan MaxRetryAfter = TimeSpan.FromSeconds(10);
        private static readonly string[] MangaBakaPrefixes = ["baka", "bakaid", "mb", "mbid", "mangabaka", "mangabakaid"];

        private readonly IHttpClient _httpClient = httpClient;
        private readonly Logger _logger = logger;
        private readonly ISeriesService _seriesService = seriesService;
        private readonly IHttpRequestBuilderFactory _requestBuilder = requestBuilder.GutterApi;

        public SeriesInfo GetSeriesInfo(Guid foreignSeriesId, Language language)
        {
            var httpRequest = _requestBuilder.Create()
                                             .SetSegment("route", $"series/{foreignSeriesId}")
                                             .AddQueryParam("language", GetLanguageCode(language))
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

        public List<Series> SearchForNewSeriesByExternalId(string source, string id, Language language) => SearchByPrefix($"{source}/{id}", language);

        public List<Series> SearchForNewSeriesByExternalLink(Uri uri, Language language)
        {
            if (uri == null || !uri.IsAbsoluteUri)
            {
                return [];
            }

            return SearchByPrefix($"uri/{Uri.EscapeDataString(uri.AbsoluteUri)}", language);
        }

        public List<Series> SearchForNewSeries(string title, Language language)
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

                var httpRequest = _requestBuilder.Create()
                                                 .SetSegment("route", "search")
                                                 .AddQueryParam("language", GetLanguageCode(language))
                                                 .AddQueryParam("q", title.ToLower().Trim())
                                                 .Build();

                var httpResponse = Get(httpRequest, GutterJsonContext.Default.SearchResponse);

                return httpResponse.Resource.Results?.Records?.SelectList(r => MapSearchResult(r, language)) ?? new List<Series>();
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
                return [];
            }
        }

        private List<Series> LookupByPrefix(string routeSuffix, Language language)
        {
            var httpRequest = _requestBuilder.Create()
                                             .SetSegment("route", $"series/{routeSuffix}")
                                             .AddQueryParam("language", GetLanguageCode(language))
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

        internal static string GetLanguageCode(Language language)
        {
            var isoLanguage = IsoLanguages.Get(language) ?? IsoLanguages.Get(Language.English);

            if (isoLanguage.CountryCode.IsNullOrWhiteSpace() || IsoLanguages.Find(isoLanguage.TwoLetterCode)?.Language == isoLanguage.Language)
            {
                return isoLanguage.TwoLetterCode;
            }

            return $"{isoLanguage.TwoLetterCode}-{isoLanguage.CountryCode}";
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

        private static string GetPublisher(List<PublisherResource> publishers, string type)
        {
            return publishers?.FirstOrDefault(p => p.Type.EqualsIgnoreCase(type) && p.Name.IsNotNullOrWhiteSpace())?.Name;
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
            if (title.Language.IsNotNullOrWhiteSpace())
            {
                var code = title.Language.ToLowerInvariant();
                var language = code switch
                {
                    "pt-br" => Language.PortugueseBrazil,
                    "es-la" => Language.SpanishLatino,
                    _ => IsoLanguages.Find(code.Split('-')[0])?.Language
                };

                if (language != null)
                {
                    return language;
                }
            }

            if (title.Comment == "Romanized")
            {
                return originalLanguage;
            }

            return FindCommentLanguage(title.Comment).Language ?? Language.Unknown;
        }

        private static CommentLanguage FindCommentLanguage(string comment)
        {
            if (comment.IsNullOrWhiteSpace())
            {
                return default;
            }

            return AlternativeTitleLanguages.FirstOrDefault(l => comment.StartsWith(l.Comment, StringComparison.Ordinal));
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

            var translations = MapTranslations(gutterSeries.Translations ?? new List<TranslationResource>());
            var originalLanguage = gutterSeries.OriginalLanguage.IsNotNullOrWhiteSpace() ? IsoLanguages.Find(gutterSeries.OriginalLanguage.ToLower())?.Language : null;
            var originalTitle = originalLanguage == null ? null : translations.FirstOrDefault(t => t.Language == originalLanguage)?.Title;
            var cleanOriginalTitle = originalTitle.IsNotNullOrWhiteSpace() ? originalTitle.CleanSeriesTitle() : null;

            if (cleanOriginalTitle.IsNullOrWhiteSpace())
            {
                cleanOriginalTitle = null;
            }

            series.Title = gutterSeries.Title;
            series.CleanTitle = gutterSeries.Title.CleanSeriesTitle();
            series.OriginalTitle = originalTitle;
            series.CleanOriginalTitle = cleanOriginalTitle;
            series.SortTitle = SeriesTitleNormalizer.Normalize(gutterSeries.Title, gutterSeries.SeriesId);

            series.OriginalLanguage = gutterSeries.OriginalLanguage.IsNotNullOrWhiteSpace()
                ? IsoLanguages.Find(gutterSeries.OriginalLanguage.ToLower())?.Language ?? Language.English
                : Language.English;

            series.FirstReleased = ParseReleased(gutterSeries.FirstReleased);
            series.LastReleased = ParseReleased(gutterSeries.LastReleased);

            if (series.FirstReleased.HasValue)
            {
                series.Year = series.FirstReleased.Value.Year;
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
            series.Publishers = gutterSeries.Publishers?.Select(p => p.Name).Where(n => n.IsNotNullOrWhiteSpace()).Distinct().ToList() ?? new List<string>();
            series.OriginalPublisher = GetPublisher(gutterSeries.Publishers, "Original");
            series.EnglishPublisher = GetPublisher(gutterSeries.Publishers, "English");
            series.Images = gutterSeries.Images?.Select(MapImage).ToList() ?? new List<MediaCover.MediaCover>();
            series.Monitored = true;

            series.Translations = translations;

            return series;
        }

        private static DateTime? ParseReleased(string value)
        {
            return DateTime.TryParseExact(value, ["yyyy-MM-dd", "yyyy-MM", "yyyy"], DateTimeFormatInfo.InvariantInfo, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var date) ? date : null;
        }

        private static List<SeriesTranslation> MapTranslations(List<TranslationResource> translations)
        {
            var result = new List<SeriesTranslation>();

            translations.ForEach(t =>
            {
                var language = t.Language.IsNotNullOrWhiteSpace() ? IsoLanguages.Find(t.Language) : null;

                if (language != null && (t.Title.IsNotNullOrWhiteSpace() || t.Overview.IsNotNullOrWhiteSpace()) && result.All(r => r.Language != language.Language))
                {
                    result.Add(new SeriesTranslation
                    {
                        Language = language.Language,
                        Title = t.Title.IsNotNullOrWhiteSpace() ? t.Title : null,
                        CleanTitle = t.Title.IsNotNullOrWhiteSpace() ? t.Title.CleanSeriesTitle() : null,
                        Overview = t.Overview
                    });
                }
            });

            return result;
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
                ExternalLinks = MapExternalLinks(resource),
                AlternativeTitles = MapAlternativeTitles(resource, series.OriginalLanguage),
                Translations = resource.Translations == null ? null : series.Translations
            };

            var collections = resource.Collections ?? new List<WorkCollectionResource>();
            var kinds = collections
                .SelectMany(c => (c.WorkIds ?? new List<Guid>()).Select(id => (Id: id, Kind: MapWorkKind(c.Kind))))
                .GroupBy(x => x.Id)
                .ToDictionary(g => g.Key, g => g.Select(x => x.Kind).Distinct().ToList());

            foreach (var work in resource.Works ?? new List<WorkResource>())
            {
                info.Works.Add(MapWork(work, kinds.TryGetValue(work.Id, out var workKinds) && workKinds.Count == 1 ? workKinds[0] : WorkKind.Unknown));
            }

            info.Bindings = resource.Bindings?.Select(b => new ForeignWorkBinding(b.ParentWorkId, b.ChildWorkId)).ToList() ?? new List<ForeignWorkBinding>();
            info.Collections = collections.Select(MapCollection).ToList();
            info.WorkReplacements = resource.WorkReplacements?.Select(r => new WorkReplacement(r.OldId, r.NewId)).ToList() ?? new List<WorkReplacement>();
            info.WorksStale = string.Equals(resource.WorksStatus, "stale", StringComparison.OrdinalIgnoreCase);

            return info;
        }

        private static Work MapWork(WorkResource resource, WorkKind kind)
        {
            var work = new Work
            {
                ForeignWorkId = resource.Id,
                Kind = kind,
                CountType = resource.CountType.EqualsIgnoreCase("extra") ? WorkCountType.Extra : WorkCountType.Main,
                Number = resource.Number,
                NumberLabel = resource.NumberLabel,
                Title = resource.Title,
                Overview = resource.Overview,
                ReleaseDate = resource.ReleaseDate,
                PageCount = resource.PageCount
            };

            if (resource.ReleaseDate.IsNotNullOrWhiteSpace() &&
                DateTime.TryParseExact(resource.ReleaseDate, "yyyy-MM-dd", DateTimeFormatInfo.InvariantInfo, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var releaseDate))
            {
                work.ReleaseDateUtc = releaseDate;
            }

            if (resource.ImageUrl.IsNotNullOrWhiteSpace())
            {
                work.Images.Add(new MediaCover.MediaCover(MediaCoverTypes.Poster, resource.ImageUrl));
            }

            return work;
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
            "other" => WorkKind.Other,
            _ => WorkKind.Unknown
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

        private readonly record struct CommentLanguage(string Comment, Language Language);
    }
}
