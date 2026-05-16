using System;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Works
{
    public class WorkCollection : ModelBase
    {
        public int SeriesId { get; set; }
        public Guid? ForeignCollectionId { get; set; }
        public WorkKind Kind { get; set; }
        public string Language { get; set; }
        public string Medium { get; set; }
        public string Format { get; set; }
        public Guid? ForeignEditionId { get; set; }
        public string EditionName { get; set; }

        public bool Synthetic => !ForeignCollectionId.HasValue;
    }
}
