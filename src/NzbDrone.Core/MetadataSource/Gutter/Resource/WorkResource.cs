using System;
using System.Collections.Generic;

namespace NzbDrone.Core.MetadataSource.Gutter.Resource
{
    public record WorkResource(
        Guid Id,
        decimal? Number,
        string NumberLabel,
        string Kind,
        string CountType,
        string Title,
        string Overview,
        string ReleaseDate,
        int? PageCount,
        string Isbn,
        List<WorkTitleResource> Titles,
        string ImageUrl,
        List<ExternalLinkResource> ExternalLinks = null);

    public record WorkTitleResource(
        string Language,
        string Title);

    public record WorkBindingResource(
        Guid ParentWorkId,
        Guid ChildWorkId);

    public record WorkCollectionResource(
        Guid? CollectionId,
        string Kind,
        string Language,
        string Medium,
        string Format,
        Guid? EditionId,
        string EditionName,
        List<Guid> WorkIds);
}
