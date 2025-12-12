using System.Collections.Generic;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Comic
{
    public class Creator : IEmbeddedDocument
    {
        public Creator()
        {
            Roles = new List<CreatorRole>();
            Images = new List<MediaCover.MediaCover>();
        }

        public string Name { get; set; }
        public string OriginalName { get; set; }
        public List<CreatorRole> Roles { get; set; }
        public List<MediaCover.MediaCover> Images { get; set; }
    }
}
