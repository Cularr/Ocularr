using System;
using System.Collections.Generic;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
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
            AlternativeTitles = new List<AlternativeTitle>();
            ExternalLinks = new List<ExternalLink>();
            WorkReplacements = new List<WorkReplacement>();
        }

        public Series Series { get; set; }
        public List<Work> Works { get; set; }
        public List<ForeignWorkBinding> Bindings { get; set; }
        public List<ForeignWorkCollection> Collections { get; set; }
        public List<AlternativeTitle> AlternativeTitles { get; set; }
        public List<ExternalLink> ExternalLinks { get; set; }
        public List<SeriesTranslation> Translations { get; set; }
        public List<WorkReplacement> WorkReplacements { get; set; }
        public bool WorksStale { get; set; }
    }

    public record ForeignWorkBinding(Guid ParentWorkId, Guid ChildWorkId);

    public record ForeignWorkCollection(WorkCollection Collection, List<Guid> WorkIds);
}
