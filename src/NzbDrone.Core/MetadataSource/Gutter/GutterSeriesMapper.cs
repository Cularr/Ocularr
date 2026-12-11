using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MetadataSource.Gutter.Resource;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.MetadataSource.Gutter
{
    public interface IGutterSeriesMapper
    {
        Series MapSeries(SeriesResource gutterSeries, Language language);
        SeriesInfo MapSeriesInfo(SeriesResource resource, Language language);
    }

    public class GutterSeriesMapper : IGutterSeriesMapper
    {
        private readonly IGutterTitleMapper _titleMapper;
        private readonly IGutterWorkMapper _workMapper;

        public GutterSeriesMapper(IGutterTitleMapper titleMapper, IGutterWorkMapper workMapper)
        {
            _titleMapper = titleMapper;
            _workMapper = workMapper;
        }

        public Series MapSeries(SeriesResource gutterSeries, Language language)
        {
            var series = new Series();
            series.Language = language;
            series.ForeignSeriesId = gutterSeries.SeriesId;

            var originalLanguage = gutterSeries.OriginalLanguage.IsNotNullOrWhiteSpace() ? IsoLanguages.Find(gutterSeries.OriginalLanguage.ToLower())?.Language : null;
            var translations = _titleMapper.MapTranslations(gutterSeries, originalLanguage ?? Language.English);
            var originalTitle = originalLanguage == null ? null : _titleMapper.MapOriginalTitle(gutterSeries, originalLanguage);
            var cleanOriginalTitle = originalTitle.IsNotNullOrWhiteSpace() ? originalTitle.CleanSeriesTitle() : null;

            if (cleanOriginalTitle.IsNullOrWhiteSpace())
            {
                cleanOriginalTitle = null;
            }

            series.MainTitle = _titleMapper.MapMainTitle(gutterSeries);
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
            series.ExternalLinks = _workMapper.MapExternalLinks(gutterSeries.ExternalLinks);
            series.AlternativeTitles = _titleMapper.MapAlternativeTitles(gutterSeries, series.OriginalLanguage);

            series.Translations = translations;
            series.Localize(translations);

            return series;
        }

        public SeriesInfo MapSeriesInfo(SeriesResource resource, Language language)
        {
            var series = MapSeries(resource, language);
            var info = new SeriesInfo
            {
                Series = series,
                ExternalLinks = _workMapper.MapExternalLinks(resource.ExternalLinks),
                AlternativeTitles = series.AlternativeTitles,
                Translations = series.Translations
            };

            foreach (var work in resource.Works ?? new List<WorkResource>())
            {
                info.Works.Add(_workMapper.MapWork(work, series));
            }

            info.Bindings = resource.Bindings?.Select(b => new ForeignWorkBinding(b.ParentWorkId, b.ChildWorkId, b.Position)).ToList() ?? new List<ForeignWorkBinding>();
            info.Collections = resource.Collections?.Select(_workMapper.MapCollection).ToList() ?? new List<ForeignWorkCollection>();
            info.WorkReplacements = resource.WorkReplacements?.Select(r => new WorkReplacement(r.OldId, r.NewId)).ToList() ?? new List<WorkReplacement>();
            info.WorksStale = string.Equals(resource.WorksStatus, "stale", StringComparison.OrdinalIgnoreCase);

            return info;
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

        private static DateTime? ParseReleased(string value)
        {
            return DateTime.TryParseExact(value, ["yyyy-MM-dd", "yyyy-MM", "yyyy"], DateTimeFormatInfo.InvariantInfo, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var date) ? date : null;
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
    }
}
