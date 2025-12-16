using System;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Comic
{
    public class ExternalLink : IEmbeddedDocument
    {
        public string Name { get; set; }
        public Uri Url { get; set; }
        public string Id { get; set; }
    }
}
