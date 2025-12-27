using System;
using System.Collections.Generic;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Comic
{
    // Rename to Chapter
    public class Episode : ModelBase, IComparable
    {
        public Episode()
        {
            Images = new List<MediaCover.MediaCover>();
        }

        public const string RELEASE_DATE_FORMAT = "yyyy-MM-dd";

        public int SeriesId { get; set; }
        public int TvdbId { get; set; } // Rename to MBId or ForeignId

        // Remap to chapter file id
        public int EpisodeFileId { get; set; }
        public int VolumeNumber { get; set; }

        // Rename to chapter number with decimal
        public int EpisodeNumber { get; set; }
        public string Title { get; set; }
        public string ReleaseDate { get; set; }
        public DateTime? ReleaseDateUtc { get; set; }
        public string Overview { get; set; }
        public bool Monitored { get; set; }

        // Rename to AbsoluteChapterNumber
        public int? AbsoluteEpisodeNumber { get; set; }
        public int? SceneAbsoluteEpisodeNumber { get; set; }
        public int? SceneVolumeNumber { get; set; }

        // Rename to SceneChapterNumber
        public int? SceneEpisodeNumber { get; set; }

        // Remove not provided by source
        public int? ReleasedAfterVolumeNumber { get; set; }
        public int? ReleasedBeforeVolumeNumber { get; set; }
        public int? ReleasedBeforeEpisodeNumber { get; set; }
        public bool UnverifiedSceneNumbering { get; set; }
        public Ratings Ratings { get; set; }
        public List<MediaCover.MediaCover> Images { get; set; }
        public DateTime? LastSearchTime { get; set; }
        public int PageCount { get; set; }
        public string FinaleType { get; set; }

        public string SeriesTitle { get; private set; }

        // Remap to chapter file
        public LazyLoaded<EpisodeFile> EpisodeFile { get; set; }

        public Series Series { get; set; }

        public bool HasFile => EpisodeFileId > 0;

        // Remap to AbsoluteChapterNumberAdded
        public bool AbsoluteEpisodeNumberAdded { get; set; }

        public override string ToString()
        {
            return string.Format("[{0}]{1}", Id, Title.NullSafe());
        }

        // Update to support decimal comparison for chapter numbers
        public int CompareTo(object obj)
        {
            var other = (Episode)obj;

            if (VolumeNumber > other.VolumeNumber)
            {
                return 1;
            }

            if (VolumeNumber < other.VolumeNumber)
            {
                return -1;
            }

            if (EpisodeNumber > other.EpisodeNumber)
            {
                return 1;
            }

            if (EpisodeNumber < other.EpisodeNumber)
            {
                return -1;
            }

            return 0;
        }
    }
}
