using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.ImportLists.MangaUpdates
{
    public enum MangaUpdatesList
    {
        [FieldOption(label: "ImportListsMangaUpdatesSettingsListReading")]
        Reading = 0,

        [FieldOption(label: "ImportListsMangaUpdatesSettingsListWish")]
        Wish = 1,

        [FieldOption(label: "ImportListsMangaUpdatesSettingsListComplete")]
        Complete = 2,

        [FieldOption(label: "ImportListsMangaUpdatesSettingsListUnfinished")]
        Unfinished = 3,

        [FieldOption(label: "ImportListsMangaUpdatesSettingsListOnHold")]
        OnHold = 4
    }
}
