using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.MediaFiles
{
    public class WorkFileWork : ModelBase
    {
        public int WorkFileId { get; set; }
        public int WorkId { get; set; }
    }
}
