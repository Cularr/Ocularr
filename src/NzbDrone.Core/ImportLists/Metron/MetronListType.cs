using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.ImportLists.Metron
{
    public enum MetronListType
    {
        [FieldOption(label: "ImportListsMetronSettingsListTypePullList")]
        PullList = 0,

        [FieldOption(label: "ImportListsMetronSettingsListTypeCollection")]
        Collection = 1,

        [FieldOption(label: "ImportListsMetronSettingsListTypeWeeklyReleases")]
        WeeklyReleases = 2
    }
}
