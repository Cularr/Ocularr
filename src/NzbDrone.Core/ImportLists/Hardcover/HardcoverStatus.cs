using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.ImportLists.Hardcover
{
    public enum HardcoverStatus
    {
        [FieldOption(label: "All")]
        All = 0,

        [FieldOption(label: "ImportListsHardcoverSettingsStatusWantToRead")]
        WantToRead = 1,

        [FieldOption(label: "ImportListsHardcoverSettingsStatusCurrentlyReading")]
        CurrentlyReading = 2,

        [FieldOption(label: "ImportListsHardcoverSettingsStatusRead")]
        Read = 3,

        [FieldOption(label: "Paused")]
        Paused = 4,

        [FieldOption(label: "ImportListsHardcoverSettingsStatusDidNotFinish")]
        DidNotFinish = 5
    }
}
