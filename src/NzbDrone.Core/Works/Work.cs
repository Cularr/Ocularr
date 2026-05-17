using System;
using System.Collections.Generic;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Works
{
    public class Work : ModelBase
    {
        public Work()
        {
            Images = new List<MediaCover.MediaCover>();
        }

        public int SeriesId { get; set; }
        public Guid ForeignWorkId { get; set; }
        public WorkKind Kind { get; set; }
        public WorkCountType CountType { get; set; }
        public decimal? Number { get; set; }
        public string NumberLabel { get; set; }
        public string Title { get; set; }
        public string Overview { get; set; }
        public string ReleaseDate { get; set; }
        public DateTime? ReleaseDateUtc { get; set; }
        public int? PageCount { get; set; }
        public List<MediaCover.MediaCover> Images { get; set; }
        public bool Monitored { get; set; }
        public WorkFileState FileState { get; set; }
        public DateTime? LastSearchTime { get; set; }
        public DateTime Added { get; set; }

        public bool HasFile => FileState != WorkFileState.Missing;

        public override string ToString() => $"[{Id}][{Kind} {Number?.ToString() ?? NumberLabel.NullSafe()}]";
    }
}
