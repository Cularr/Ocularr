using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.ImportLists.Kitsu
{
    public enum KitsuStatus
    {
        [FieldOption(label: "All")]
        All = 0,

        [FieldOption(label: "Current")]
        Current = 1,

        [FieldOption(label: "Planned")]
        Planned = 2,

        [FieldOption(label: "Completed")]
        Completed = 3,

        [FieldOption(label: "On Hold")]
        OnHold = 4,

        [FieldOption(label: "Dropped")]
        Dropped = 5
    }
}
