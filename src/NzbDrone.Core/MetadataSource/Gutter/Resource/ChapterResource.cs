using System.Collections.Generic;

namespace NzbDrone.Core.MetadataSource.Gutter.Resource
{
    public record ChapterResource(
        int SeriesId,
        int ChapterId,
        int VolumeNumber,
        int ChapterNumber,
        int? AbsoluteChapterNumber,
        string Title,
        string Overview,
        string ReleaseDate,
        string ReleaseDateUtc,
        int? PageCount,
        int? FinaleType,
        List<ImageResource> Images);
}
