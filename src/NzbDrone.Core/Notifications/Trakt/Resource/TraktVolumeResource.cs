using System.Collections.Generic;

namespace NzbDrone.Core.Notifications.Trakt.Resource
{
    public class TraktVolumeResource
    {
        public int Number { get; set; }
        public List<TraktChapterResource> Chapters { get; set; }
    }
}
