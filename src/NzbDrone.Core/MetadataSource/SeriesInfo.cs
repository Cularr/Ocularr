using System;
using System.Collections.Generic;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MetadataSource
{
    public class SeriesInfo
    {
        public SeriesInfo()
        {
            Works = new List<Work>();
            Bindings = new List<ForeignWorkBinding>();
            Collections = new List<ForeignWorkCollection>();
            AlternateTitles = new List<SceneMapping>();
            ExternalLinks = new List<ExternalLink>();
        }

        public Series Series { get; set; }
        public List<Work> Works { get; set; }
        public List<ForeignWorkBinding> Bindings { get; set; }
        public List<ForeignWorkCollection> Collections { get; set; }
        public List<SceneMapping> AlternateTitles { get; set; }
        public List<ExternalLink> ExternalLinks { get; set; }
    }

    public record ForeignWorkBinding(Guid ParentWorkId, Guid ChildWorkId);

    public record ForeignWorkCollection(WorkCollection Collection, List<Guid> WorkIds);
}
