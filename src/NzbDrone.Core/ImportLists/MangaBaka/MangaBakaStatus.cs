using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.ImportLists.MangaBaka
{
    public enum MangaBakaStatus
    {
        [FieldOption(label: "All")]
        All = 0,

        [FieldOption(label: "ImportListsMangaBakaSettingsStatusReading")]
        Reading = 1,

        [FieldOption(label: "ImportListsMangaBakaSettingsStatusPlanToRead")]
        PlanToRead = 2,

        [FieldOption(label: "ImportListsMangaBakaSettingsStatusConsidering")]
        Considering = 3,

        [FieldOption(label: "ImportListsMangaBakaSettingsStatusRereading")]
        Rereading = 4,

        [FieldOption(label: "Paused")]
        Paused = 5,

        [FieldOption(label: "Completed")]
        Completed = 6,

        [FieldOption(label: "ImportListsMangaBakaSettingsStatusDropped")]
        Dropped = 7
    }
}
