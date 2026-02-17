using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Comic
{
    public class ExternalLink : ModelBase
    {
        public int SeriesId { get; set; }
        public string Name { get; set; }
        public string Url { get; set; }
        public string ExternalId { get; set; }
        public RelationshipType RelationshipType { get; set; }
    }
}
