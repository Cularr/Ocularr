using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.ImportLists.Comick
{
    public enum ComickStatus
    {
        [FieldOption(label: "All")]
        All = 0,

        [FieldOption(label: "ImportListsComickSettingsStatusReading")]
        Reading = 1,

        [FieldOption(label: "Completed")]
        Completed = 2,

        [FieldOption(label: "ImportListsComickSettingsStatusOnHold")]
        OnHold = 3,

        [FieldOption(label: "ImportListsComickSettingsStatusDropped")]
        Dropped = 4,

        [FieldOption(label: "ImportListsComickSettingsStatusPlanToRead")]
        PlanToRead = 5
    }
}
