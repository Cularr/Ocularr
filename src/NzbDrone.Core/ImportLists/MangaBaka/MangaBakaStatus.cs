using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.ImportLists.MangaBaka
{
    public enum MangaBakaStatus
    {
        [FieldOption(label: "All")]
        All = 0,

        [FieldOption(label: "Reading")]
        Reading = 1,

        [FieldOption(label: "Plan to Read")]
        PlanToRead = 2,

        [FieldOption(label: "Considering")]
        Considering = 3,

        [FieldOption(label: "Rereading")]
        Rereading = 4,

        [FieldOption(label: "Paused")]
        Paused = 5,

        [FieldOption(label: "Completed")]
        Completed = 6,

        [FieldOption(label: "Dropped")]
        Dropped = 7
    }
}
