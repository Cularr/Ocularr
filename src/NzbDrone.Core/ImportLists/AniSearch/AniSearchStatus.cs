using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.ImportLists.AniSearch
{
    public enum AniSearchStatus
    {
        [FieldOption(label: "All")]
        All = 0,

        [FieldOption(label: "ImportListsAniSearchSettingsStatusReading")]
        Reading = 1,

        [FieldOption(label: "Completed")]
        Completed = 2,

        [FieldOption(label: "ImportListsAniSearchSettingsStatusOnHold")]
        OnHold = 3,

        [FieldOption(label: "ImportListsAniSearchSettingsStatusDropped")]
        Dropped = 4,

        [FieldOption(label: "ImportListsAniSearchSettingsStatusBookmarked")]
        Bookmarked = 5
    }
}
