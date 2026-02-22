using System.Collections.Generic;

namespace NzbDrone.Core.MetadataSource.Gutter.Resource
{
    public record AlternativeTitleResource(
        string Title,
        int TitleType,
        string Comment,
        int? VolumeNumber,
        int? SceneVolumeNumber);

    public record CreatorResource(
        string Name,
        List<string> Roles);

    public record ExternalLinkResource(
        string Name,
        string ExternalId,
        string Url,
        int RelationshipType);

    public record VolumeResource(
        int VolumeNumber,
        string Name,
        List<ImageResource> Images);

    public record SeriesResource(
        int SeriesId,
        string Title,
        string Overview,
        string Slug,
        string OriginalLanguage,
        string Type,
        string FirstReleased,
        string LastReleased,
        string Status,
        string ContentRating,
        int? PagesPerChapter,
        RatingResource Rating,
        List<string> Tags,
        List<AlternativeTitleResource> AlternativeTitles,
        List<CreatorResource> Creators,
        List<ImageResource> Images,
        List<ExternalLinkResource> ExternalLinks,
        List<VolumeResource> Volumes,
        List<ChapterResource> Chapters);

    public record SearchResults(
        List<SeriesResource> Records);

    public record SearchResponse(
        string Status,
        SearchResults Results);
}
