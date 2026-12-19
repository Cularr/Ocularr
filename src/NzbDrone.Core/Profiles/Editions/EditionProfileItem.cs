using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Profiles.Editions
{
    public class EditionProfileItem : IEmbeddedDocument
    {
        public const string SeriesType = "seriesType";
        public const string OriginalLanguage = "original";
        public const string MetadataLanguage = "metadata";
        public const string Others = "others";

        public EditionProfileItemType Type { get; set; }
        public bool Allowed { get; set; }
        public EditionProfileMonitor Monitor { get; set; }
        public List<string> Values { get; set; }

        public EditionProfileItem()
        {
            Values = new List<string>();
        }

        public EditionProfileItem(EditionProfileItemType type, params string[] values)
        {
            Type = type;
            Allowed = true;
            Values = values.ToList();
        }
    }

    public enum EditionProfileItemType
    {
        Ordering = 0,
        Language = 1,
        Edition = 2,
        Format = 3,
        MostVolumes = 4
    }

    public enum EditionProfileMonitor
    {
        FirstAvailable = 0,
        OneForEach = 1,
        All = 2
    }
}
