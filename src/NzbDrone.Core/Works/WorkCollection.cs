using System;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.Works
{
    public class WorkCollection : ModelBase
    {
        public int SeriesId { get; set; }
        public Guid? ForeignCollectionId { get; set; }
        public WorkKind Kind { get; set; }
        public string Language { get; set; }
        public string Medium { get; set; }
        public string Format { get; set; }
        public Guid? ForeignEditionId { get; set; }
        public string EditionName { get; set; }
        public bool Monitored { get; set; }

        public bool Synthetic => !ForeignCollectionId.HasValue;

        public Language GetLanguage()
        {
            if (Language.IsNullOrWhiteSpace())
            {
                return Languages.Language.Unknown;
            }

            return IsoLanguages.Find(Language)?.Language ?? Languages.Language.Unknown;
        }
    }
}
