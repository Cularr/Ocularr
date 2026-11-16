using System;
using System.Collections.Generic;

namespace NzbDrone.Core.MetadataSource.Gutter.Resource
{
    public record AlternativeTitleResource(
        string Title,
        int TitleType,
        string Comment,
        int? VolumeNumber,
        int? SceneVolumeNumber,
        string Language = null,
        bool IsLocalisation = false,
        string Overview = null);

    public record CreatorResource(
        string Name,
        List<string> Roles);

    public record PublisherResource(
        string Name,
        string Type,
        string Note);

    public record ExternalLinkResource(
        string Name,
        string ExternalId,
        string Url,
        int RelationshipType);

    public record SeriesResource(
        Guid SeriesId,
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
        List<PublisherResource> Publishers,
        List<ImageResource> Images,
        List<ExternalLinkResource> ExternalLinks,
        List<WorkResource> Works,
        List<WorkBindingResource> Bindings,
        List<WorkCollectionResource> Collections,
        string WorksStatus = null,
        string ChapterTerm = null,
        List<WorkReplacementResource> WorkReplacements = null);

    public record WorkReplacementResource(
        Guid OldId,
        Guid NewId);

    public record SearchResults(
        List<SeriesResource> Records);

    public record SearchResponse(
        string Status,
        SearchResults Results);
}
