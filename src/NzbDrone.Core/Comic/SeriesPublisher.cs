using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Comic
{
    public class SeriesPublisher : IEmbeddedDocument
    {
        public string Name { get; set; }
        public PublisherType Type { get; set; }
    }
}
