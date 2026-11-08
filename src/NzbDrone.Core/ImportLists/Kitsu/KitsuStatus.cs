using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.ImportLists.Kitsu
{
    public enum KitsuStatus
    {
        [FieldOption(label: "All")]
        All = 0,

        [FieldOption(label: "ImportListsKitsuSettingsStatusCurrent")]
        Current = 1,

        [FieldOption(label: "ImportListsKitsuSettingsStatusPlanned")]
        Planned = 2,

        [FieldOption(label: "Completed")]
        Completed = 3,

        [FieldOption(label: "ImportListsKitsuSettingsStatusOnHold")]
        OnHold = 4,

        [FieldOption(label: "ImportListsKitsuSettingsStatusDropped")]
        Dropped = 5
    }
}
