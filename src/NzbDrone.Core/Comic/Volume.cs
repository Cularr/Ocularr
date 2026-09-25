using System.Collections.Generic;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Comic
{
    public class Volume : IEmbeddedDocument
    {
        public Volume()
        {
            Images = new List<MediaCover.MediaCover>();
        }

        public int VolumeNumber { get; set; }
        public bool Monitored { get; set; }
        public List<MediaCover.MediaCover> Images { get; set; }
    }
}
