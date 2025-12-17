using System;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Comic
{
    public class ExternalLink : ModelBase
    {
        public int SeriesId { get; set; }
        public string Name { get; set; }
        public Uri Url { get; set; }
        public string ExternalId { get; set; }
        public RelationshipType RelationshipType { get; set; }
    }
}
