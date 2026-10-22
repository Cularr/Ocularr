using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.ImportLists.Metron
{
    public enum MetronListType
    {
        [FieldOption(label: "Pull List")]
        PullList = 0,

        [FieldOption(label: "Collection")]
        Collection = 1,

        [FieldOption(label: "Weekly Releases")]
        WeeklyReleases = 2
    }
}
