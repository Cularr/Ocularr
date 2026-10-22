using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.ImportLists.MangaUpdates
{
    public enum MangaUpdatesList
    {
        [FieldOption(label: "Reading List")]
        Reading = 0,

        [FieldOption(label: "Wish List")]
        Wish = 1,

        [FieldOption(label: "Complete List")]
        Complete = 2,

        [FieldOption(label: "Unfinished List")]
        Unfinished = 3,

        [FieldOption(label: "On Hold List")]
        OnHold = 4
    }
}
