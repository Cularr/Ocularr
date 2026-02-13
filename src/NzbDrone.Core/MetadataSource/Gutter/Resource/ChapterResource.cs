using System.Collections.Generic;

namespace NzbDrone.Core.MetadataSource.Gutter.Resource
{
    public class ChapterResource
    {
        public int SeriesId { get; set; }
        public int ChapterId { get; set; }
        public int VolumeNumber { get; set; }
        public int ChapterNumber { get; set; }
        public int? AbsoluteChapterNumber { get; set; }

        public string Title { get; set; }
        public string Overview { get; set; }
        public string ReleaseDate { get; set; }
        public string ReleaseDateUtc { get; set; }
        public int? PageCount { get; set; }
        public int? FinaleType { get; set; }
        public List<ImageResource> Images { get; set; }
    }
}
