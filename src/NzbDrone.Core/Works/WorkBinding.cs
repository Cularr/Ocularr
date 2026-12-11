using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Works
{
    public class WorkBinding : ModelBase
    {
        public int SeriesId { get; set; }
        public int ParentWorkId { get; set; }
        public int ChildWorkId { get; set; }
        public int? Position { get; set; }
    }
}
