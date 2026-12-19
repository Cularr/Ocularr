using System.Collections.Generic;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Profiles.Editions
{
    public class EditionProfile : ModelBase
    {
        public string Name { get; set; }
        public List<EditionProfileItem> Items { get; set; }

        public EditionProfile()
        {
            Items = new List<EditionProfileItem>
            {
                new(EditionProfileItemType.Ordering, EditionProfileItem.SeriesType),
                new(EditionProfileItemType.Language, EditionProfileItem.OriginalLanguage, EditionProfileItem.MetadataLanguage),
                new(EditionProfileItemType.Edition, "Standard Edition", "Deluxe", "Color"),
                new(EditionProfileItemType.Format, "paperback", "digital", "hardcover", "print"),
                new(EditionProfileItemType.MostVolumes)
            };
        }
    }
}
