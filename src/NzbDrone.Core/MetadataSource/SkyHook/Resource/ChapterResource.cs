using System;

namespace NzbDrone.Core.MetadataSource.SkyHook.Resource
{
    public class ChapterResource
    {
        public int BakaId { get; set; }
        public int VolumeNumber { get; set; }
        public int ChapterNumber { get; set; }
        public int? AbsoluteChapterNumber { get; set; }
        public int? ReleasedAfterVolumeNumber { get; set; }
        public int? ReleasedBeforeVolumeNumber { get; set; }
        public int? ReleasedBeforeChapterNumber { get; set; }
        public string Title { get; set; }
        public string ReleaseDate { get; set; }
        public DateTime? ReleaseDateUtc { get; set; }
        public int Runtime { get; set; }
        public string FinaleType { get; set; }
        public RatingResource Rating { get; set; }
        public string Overview { get; set; }
        public string Image { get; set; }
    }
}
