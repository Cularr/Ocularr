using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.ImportLists.Bangumi
{
    public enum BangumiListType
    {
        [FieldOption(label: "ImportListsBangumiSettingsListTypeCollection")]
        Collection = 0,

        [FieldOption(label: "ImportListsBangumiSettingsListTypeIndex")]
        Index = 1
    }
}
