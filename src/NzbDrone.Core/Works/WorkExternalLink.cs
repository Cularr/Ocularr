using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Works
{
    public class WorkExternalLink : ModelBase
    {
        public int WorkId { get; set; }
        public string Name { get; set; }
        public string Url { get; set; }
        public string ExternalId { get; set; }
        public RelationshipType RelationshipType { get; set; }
    }
}
