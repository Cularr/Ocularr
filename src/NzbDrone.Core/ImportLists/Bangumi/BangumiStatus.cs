using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.ImportLists.Bangumi
{
    public enum BangumiStatus
    {
        [FieldOption(label: "All")]
        All = 0,

        [FieldOption(label: "ImportListsBangumiSettingsStatusWish")]
        Wish = 1,

        [FieldOption(label: "ImportListsBangumiSettingsStatusDone")]
        Done = 2,

        [FieldOption(label: "ImportListsBangumiSettingsStatusDoing")]
        Doing = 3,

        [FieldOption(label: "ImportListsBangumiSettingsStatusOnHold")]
        OnHold = 4,

        [FieldOption(label: "ImportListsBangumiSettingsStatusDropped")]
        Dropped = 5
    }
}
