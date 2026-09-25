using System.Collections.Generic;

namespace NzbDrone.Core.MetadataSource.SkyHook.Resource
{
    public class VolumeResource
    {
        public VolumeResource()
        {
            Images = new List<ImageResource>();
        }

        public int VolumeNumber { get; set; }
        public List<ImageResource> Images { get; set; }
    }
}
