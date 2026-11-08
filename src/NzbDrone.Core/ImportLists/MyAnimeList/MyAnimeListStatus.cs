using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.ImportLists.MyAnimeList
{
    public enum MyAnimeListStatus
    {
        [FieldOption(label: "All")]
        All = 0,

        [FieldOption(label: "ImportListsMyAnimeListSettingsStatusReading")]
        Reading = 1,

        [FieldOption(label: "Completed")]
        Completed = 2,

        [FieldOption(label: "ImportListsMyAnimeListSettingsStatusOnHold")]
        OnHold = 3,

        [FieldOption(label: "ImportListsMyAnimeListSettingsStatusDropped")]
        Dropped = 4,

        [FieldOption(label: "ImportListsMyAnimeListSettingsStatusPlanToRead")]
        PlanToRead = 5
    }
}
