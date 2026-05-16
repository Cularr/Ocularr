using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Works
{
    public class WorkCollectionMember : ModelBase
    {
        public int SeriesId { get; set; }
        public int CollectionId { get; set; }
        public int WorkId { get; set; }
        public int Position { get; set; }
    }
}
