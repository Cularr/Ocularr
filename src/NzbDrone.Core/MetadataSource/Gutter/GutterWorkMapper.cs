using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles.BookMetadata;
using NzbDrone.Core.MetadataSource.Gutter.Resource;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MetadataSource.Gutter
{
    public interface IGutterWorkMapper
    {
        Work MapWork(WorkResource resource, Series series);
        ForeignWorkCollection MapCollection(WorkCollectionResource resource);
        List<ExternalLink> MapExternalLinks(List<ExternalLinkResource> externalLinks);
    }

    public class GutterWorkMapper : IGutterWorkMapper
    {
        private readonly IGutterTitleMapper _titleMapper;

        public GutterWorkMapper(IGutterTitleMapper titleMapper)
        {
            _titleMapper = titleMapper;
        }

        public Work MapWork(WorkResource resource, Series series)
        {
            var work = new Work
            {
                ForeignWorkId = resource.Id,
                ForeignSeriesId = resource.SeriesId ?? series.ForeignSeriesId,
                Kind = resource.Kind.ToWorkKind(),
                CountType = resource.Extra ? WorkCountType.Extra : WorkCountType.Main,
                Number = resource.Number,
                NumberLabel = string.Equals(resource.NumberLabel, "[nn]", StringComparison.OrdinalIgnoreCase) ? null : resource.NumberLabel,
                MainTitle = resource.Title,
                Titles = _titleMapper.MapWorkTitles(resource.Titles),
                Overview = resource.Overview,
                ReleaseDate = resource.ReleaseDate,
                PageCount = resource.PageCount,
                Isbn = IsbnValidator.ToIsbn13(resource.Isbn),
                ExternalLinks = MapExternalLinks(resource.Links)
            };

            work.Title = work.PickTitle(series.Language, series.OriginalLanguage);
            work.ReleaseDateUtc = ParseReleaseDate(resource.ReleaseDate);

            if (resource.ImageUrl.IsNotNullOrWhiteSpace())
            {
                work.Images.Add(new MediaCover.MediaCover(MediaCoverTypes.Poster, resource.ImageUrl));
            }

            return work;
        }

        public ForeignWorkCollection MapCollection(WorkCollectionResource resource)
        {
            var collection = new WorkCollection
            {
                ForeignCollectionId = resource.CollectionId,
                Kind = resource.Kind.ToWorkKind(),
                Language = resource.Language,
                Medium = resource.Medium.ToMedium(),
                ForeignEditionId = resource.EditionId,
                EditionName = resource.EditionName
            };

            return new ForeignWorkCollection(collection, resource.WorkIds ?? new List<Guid>());
        }

        public List<ExternalLink> MapExternalLinks(List<ExternalLinkResource> externalLinks)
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
    }
}
