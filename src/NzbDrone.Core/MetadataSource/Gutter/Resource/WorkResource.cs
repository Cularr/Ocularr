using System;
using System.Collections.Generic;

namespace NzbDrone.Core.MetadataSource.Gutter.Resource
{
    public record WorkResource(
        Guid Id,
        decimal? Number,
        string NumberLabel,
        int? Kind,
        bool Extra,
        string Title,
        string Overview,
        string ReleaseDate,
        int? PageCount,
        string Isbn,
        List<WorkTitleResource> Titles,
        string ImageUrl,
        List<ExternalLinkResource> Links = null,
        Guid? SeriesId = null);

    public record WorkTitleResource(
        string Language,
        string Title,
        List<string> AlsoIn = null);

    public record WorkBindingResource(
        Guid ParentWorkId,
        Guid ChildWorkId,
        int? Position = null);

    public record WorkCollectionResource(
        Guid? CollectionId,
        int? Kind,
        string Language,
        int Medium,
        Guid? EditionId,
        string EditionName,
        List<Guid> WorkIds);
}
